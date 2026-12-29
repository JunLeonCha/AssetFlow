namespace AssetFlow.Application.Common.Settings;

/// <summary>Durée de vie d'une session serveur, fournie par la configuration.</summary>
public sealed record SessionSettings(TimeSpan Lifetime);
