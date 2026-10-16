using NodaTime;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Someday.Core;

namespace Someday.Desktop;

public sealed class MainViewModel : INotifyPropertyChanged
{
    public EventCollection Events
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    } = new EventCollection([]);

    public required DateTimeZone TimeZone
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    public LocalDate StartDate
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
        }
    }

    public override string ToString()
    {
        return $"ViewModel: StartDate = {StartDate}";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
