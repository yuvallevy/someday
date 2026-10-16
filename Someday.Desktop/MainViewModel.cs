using NodaTime;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Someday.Core;
using Someday.Core.EventTypes;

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

    public CalendarSyncState State
    {
        get;
        private set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
        }
    } = CalendarSyncState.SignedOut;

    public string StatusMessage
    {
        get;
        private set
        {
            if (field == value) return;
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    public async Task LoadEvents()
    {
        State = CalendarSyncState.Loading;
        StatusMessage = "Loading events...";

        // Sleep for 2 seconds to simulate a long-running operation.
        await Task.Delay(2000);
        Events = new EventCollection(new List<IEvent>
        {
            new TimedEvent(
                "Sample Event",
                "This is a sample event.",
                new ZonedDateTime(new LocalDateTime(2026, 9, 14, 6, 0, 0, 0, CalendarSystem.Gregorian),
                    DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4)),
                new ZonedDateTime(new LocalDateTime(2026, 9, 14, 7, 0, 0, 0, CalendarSystem.Gregorian),
                    DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4))
            ),
            new TimedEvent(
                "Sample event with longer name",
                "This is a sample event.",
                new ZonedDateTime(new LocalDateTime(2026, 9, 15, 7, 15, 0, 0, CalendarSystem.Gregorian),
                    DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4)),
                new ZonedDateTime(new LocalDateTime(2026, 9, 15, 8, 45, 0, 0, CalendarSystem.Gregorian),
                    DateTimeZoneProviders.Tzdb["America/New_York"], Offset.FromHours(-4))
            )
        });
        State = CalendarSyncState.Ready;
        StatusMessage = string.Empty;
    }

    public override string ToString() => $"ViewModel: State = {State}, StartDate = {StartDate}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
