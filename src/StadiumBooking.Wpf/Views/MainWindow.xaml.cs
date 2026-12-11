using System.Windows;
using StadiumBooking.Wpf.ViewModels;

namespace StadiumBooking.Wpf.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Collega la vista 3D ai settori del ViewModel (isolata nello strato View)
        Stadium3D.BindSectors(viewModel.Sectors);
        Stadium3D.SectorSelected += viewModel.SelectSector;
    }
}
