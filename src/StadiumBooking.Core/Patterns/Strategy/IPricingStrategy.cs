using StadiumBooking.Core.Domain;

namespace StadiumBooking.Core.Patterns.Strategy;

/// <summary>
/// STRATEGY PATTERN (Interfaccia):
/// Definisce l'algoritmo intercambiabile per calcolare il prezzo unitario di un settore
/// in base al tipo di evento e alla disponibilità residua.
/// </summary>
public interface IPricingStrategy
{
    string StrategyName { get; }
    decimal CalculateUnitPrice(SectorState sector);
}
