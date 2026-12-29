namespace AssetFlow.Application.Common.Settings;

/// <summary>Paramètres de l'application visibles par les utilisateurs, comme l'origine du frontend pour les liens des étiquettes.</summary>
public sealed record AppSettings(string PublicOrigin);
