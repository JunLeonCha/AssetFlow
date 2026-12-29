namespace AssetFlow.Application.Common.Ports;

/// <summary>Source de l'heure courante. Permet de figer le temps dans les tests.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
