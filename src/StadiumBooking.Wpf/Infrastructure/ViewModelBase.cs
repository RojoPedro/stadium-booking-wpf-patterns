using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace StadiumBooking.Wpf.Infrastructure;

/// <summary>
/// Implementazione esplicita e leggibile di INotifyPropertyChanged (Observer Pattern di WPF/MVVM).
/// Nessun source generator "magico": qui vedi esattamente come la View viene avvisata dei cambiamenti.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
