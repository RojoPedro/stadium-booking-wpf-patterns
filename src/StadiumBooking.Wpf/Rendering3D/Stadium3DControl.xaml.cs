using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using StadiumBooking.Core.Domain;
using StadiumBooking.Wpf.ViewModels;

namespace StadiumBooking.Wpf.Rendering3D;

/// <summary>
/// Controllo 3D modulare dello stadio: gestisce hit-testing hover/click,
/// overlay dati del settore e colorazione dinamica in base alla disponibilità.
/// </summary>
public partial class Stadium3DControl : UserControl
{
    private readonly Dictionary<Model3D, SectorId> _modelToSector = [];
    private readonly Dictionary<SectorId, GeometryModel3D> _sectorToModel = [];
    private readonly Dictionary<SectorId, SectorViewModel> _sectorsById = [];
    private ObservableCollection<SectorViewModel>? _boundSectors;
    private SectorId? _hoveredSector;
    private bool _isDraggingCamera;
    private Point _lastDragPoint;

    public event Action<SectorId>? SectorSelected;

    public Stadium3DControl()
    {
        InitializeComponent();
        BuildScene();
        UpdateCameraPosition(CameraAngleSlider.Value);
        Unloaded += OnControlUnloaded;
    }

    public void BindSectors(ObservableCollection<SectorViewModel> sectors)
    {
        UnsubscribeFromSectors();

        _boundSectors = sectors;
        _boundSectors.CollectionChanged += OnSectorsCollectionChanged;
        SyncSectorsAndMaterials();
    }

    private void BuildScene()
    {
        // Base scura e campo verde
        SceneGroup.Children.Add(new GeometryModel3D(
            StadiumMeshBuilder.CreateStadiumBase(),
            new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(30, 41, 59)))));

        SceneGroup.Children.Add(new GeometryModel3D(
            StadiumMeshBuilder.CreatePitch(),
            new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(22, 101, 52)))));

        SceneGroup.Children.Add(new GeometryModel3D(
            StadiumMeshBuilder.CreatePitchLines(),
            new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(226, 232, 240)))));

        // 6 blocchi modulari cliccabili
        foreach (SectorId sectorId in Enum.GetValues<SectorId>())
        {
            var model = new GeometryModel3D(
                StadiumMeshBuilder.CreateSectorMesh(sectorId),
                CreateSectorMaterial(SectorOccupancyBand.Closed, isHighlighted: false));

            _modelToSector[model] = sectorId;
            _sectorToModel[sectorId] = model;
            SceneGroup.Children.Add(model);
        }
    }

    private void OnSectorsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncSectorsAndMaterials();
    }

    private void SyncSectorsAndMaterials()
    {
        foreach (var vm in _sectorsById.Values)
            vm.PropertyChanged -= OnSectorViewModelPropertyChanged;

        _sectorsById.Clear();

        if (_boundSectors is null)
            return;

        foreach (var vm in _boundSectors)
        {
            _sectorsById[vm.SectorId] = vm;
            vm.PropertyChanged += OnSectorViewModelPropertyChanged;
            UpdateSectorMaterial(vm.SectorId);
        }

        if (_hoveredSector is SectorId hovered && _sectorsById.TryGetValue(hovered, out var hoveredVm))
            UpdateHoverOverlayContent(hoveredVm);
    }

    private void OnSectorViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is SectorViewModel vm)
        {
            UpdateSectorMaterial(vm.SectorId);
            if (_hoveredSector == vm.SectorId)
                UpdateHoverOverlayContent(vm);
        }
    }

    private void UpdateSectorMaterial(SectorId sectorId)
    {
        if (!_sectorToModel.TryGetValue(sectorId, out var model))
            return;

        bool isHighlighted = _hoveredSector == sectorId
            || (_sectorsById.TryGetValue(sectorId, out var vm) && vm.IsSelected);

        var band = _sectorsById.TryGetValue(sectorId, out var sectorVm)
            ? sectorVm.OccupancyBand
            : SectorOccupancyBand.Closed;

        model.Material = CreateSectorMaterial(band, isHighlighted);
    }

    private static Material CreateSectorMaterial(SectorOccupancyBand band, bool isHighlighted)
    {
        Color baseColor = band switch
        {
            SectorOccupancyBand.HighAvailability => Color.FromRgb(16, 185, 129),   // Verde smeraldo
            SectorOccupancyBand.MediumAvailability => Color.FromRgb(245, 158, 11), // Ambra
            SectorOccupancyBand.LowOrSoldOut => Color.FromRgb(239, 68, 68),        // Rosso corallo
            _ => Color.FromRgb(71, 85, 105)                                        // Grigio ardesia (Chiuso)
        };

        var group = new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(new SolidColorBrush(baseColor)));

        if (isHighlighted)
        {
            group.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromArgb(95, 56, 189, 248))));
        }

        return group;
    }

    private void OnViewportMouseMove(object sender, MouseEventArgs e)
    {
        Point pos = e.GetPosition(StadiumViewport);

        if (_isDraggingCamera && e.RightButton == MouseButtonState.Pressed)
        {
            double deltaX = pos.X - _lastDragPoint.X;
            _lastDragPoint = pos;
            double nextAngle = (CameraAngleSlider.Value - deltaX * 0.5) % 360.0;
            if (nextAngle < 0) nextAngle += 360.0;
            CameraAngleSlider.Value = nextAngle;
            return;
        }

        SectorId? hit = HitTestSector(pos);
        if (hit != _hoveredSector)
        {
            SectorId? previous = _hoveredSector;
            _hoveredSector = hit;

            if (previous.HasValue) UpdateSectorMaterial(previous.Value);
            if (_hoveredSector.HasValue) UpdateSectorMaterial(_hoveredSector.Value);
        }

        if (_hoveredSector.HasValue && _sectorsById.TryGetValue(_hoveredSector.Value, out var sectorVm))
        {
            Cursor = Cursors.Hand;
            UpdateHoverOverlayContent(sectorVm);
            PositionHoverOverlay(pos);
            HoverOverlay.Visibility = Visibility.Visible;
        }
        else
        {
            Cursor = Cursors.Arrow;
            HoverOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void OnViewportMouseLeave(object sender, MouseEventArgs e)
    {
        _isDraggingCamera = false;
        if (_hoveredSector.HasValue)
        {
            SectorId previous = _hoveredSector.Value;
            _hoveredSector = null;
            UpdateSectorMaterial(previous);
        }

        HoverOverlay.Visibility = Visibility.Collapsed;
        Cursor = Cursors.Arrow;
    }

    private void OnViewportMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        SectorId? hit = HitTestSector(e.GetPosition(StadiumViewport));
        if (hit.HasValue)
        {
            SectorSelected?.Invoke(hit.Value);
        }
    }

    private void OnViewportMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDraggingCamera = true;
        _lastDragPoint = e.GetPosition(StadiumViewport);
        StadiumViewport.CaptureMouse();
    }

    private void OnViewportMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDraggingCamera = false;
        StadiumViewport.ReleaseMouseCapture();
    }

    private SectorId? HitTestSector(Point point)
    {
        SectorId? hitSector = null;

        VisualTreeHelper.HitTest(
            StadiumViewport,
            null,
            result =>
            {
                if (result is RayMeshGeometry3DHitTestResult rayHit
                    && _modelToSector.TryGetValue(rayHit.ModelHit, out SectorId id))
                {
                    hitSector = id;
                    return HitTestResultBehavior.Stop;
                }
                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(point));

        return hitSector;
    }

    private void UpdateHoverOverlayContent(SectorViewModel vm)
    {
        HoverSectorName.Text = vm.Name;
        HoverStatus.Text = vm.StatusLabel;
        HoverAvailability.Text = vm.AvailabilityDisplay;
        HoverPrice.Text = vm.PriceDisplay;
    }

    private void PositionHoverOverlay(Point cursor)
    {
        double left = cursor.X + 16;
        double top = cursor.Y + 16;

        double maxLeft = Math.Max(0, ActualWidth - 230);
        double maxTop = Math.Max(0, ActualHeight - 110);

        Canvas.SetLeft(HoverOverlay, Math.Clamp(left, 8, maxLeft));
        Canvas.SetTop(HoverOverlay, Math.Clamp(top, 48, maxTop));
    }

    private void OnCameraAngleChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (MainCamera is not null)
            UpdateCameraPosition(e.NewValue);
    }

    private void UpdateCameraPosition(double angleDegrees)
    {
        double rad = angleDegrees * Math.PI / 180.0;
        double radius = 19.5;
        double height = 13.5;

        double x = radius * Math.Sin(rad);
        double z = radius * Math.Cos(rad);

        MainCamera.Position = new Point3D(x, height, z);
        MainCamera.LookDirection = new Vector3D(-x, -height + 0.5, -z);
    }

    private void OnControlUnloaded(object sender, RoutedEventArgs e)
    {
        UnsubscribeFromSectors();
    }

    private void UnsubscribeFromSectors()
    {
        if (_boundSectors is not null)
            _boundSectors.CollectionChanged -= OnSectorsCollectionChanged;

        foreach (var vm in _sectorsById.Values)
            vm.PropertyChanged -= OnSectorViewModelPropertyChanged;

        _sectorsById.Clear();
    }
}
