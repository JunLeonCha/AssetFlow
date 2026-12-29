namespace AssetFlow.Domain.Inventory;

/// <summary>État d'un actif. Il est dérivé de l'archivage et de l'existence d'un prêt ouvert, jamais stocké.</summary>
public enum AssetStatus
{
    Available = 0,
    Loaned = 1,
    Archived = 2,
}
