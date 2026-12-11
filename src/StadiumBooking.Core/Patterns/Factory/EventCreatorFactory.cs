using StadiumBooking.Core.Domain;

namespace StadiumBooking.Core.Patterns.Factory;

/// <summary>
/// SIMPLE FACTORY: centralizza in un solo punto l'associazione tra EventType e il relativo Creator.
/// </summary>
public class EventCreatorFactory
{
    public StadiumEventCreator GetCreator(EventType eventType) => eventType switch
    {
        EventType.ChampionshipMatch => new ChampionshipMatchCreator(),
        EventType.LiveConcert => new LiveConcertCreator(),
        EventType.DerbyFinal => new DerbyFinalCreator(),
        _ => throw new ArgumentOutOfRangeException(nameof(eventType), $"Tipo evento non supportato: {eventType}")
    };
}
