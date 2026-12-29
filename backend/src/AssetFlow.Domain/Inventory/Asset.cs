using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Inventory;

/// <summary>
/// Unité physique unique de matériel (AS-01), rattachée à une organisation.
/// Les prêts vivent dans leur propre agrégat : l'actif reçoit seulement le fait « est prêté ou non ».
/// </summary>
public sealed class Asset : Entity
{
    private Asset()
    {
    }

    private Asset(
        Guid id,
        Guid organizationId,
        InventoryCode inventoryCode,
        AssetName name,
        AssetCategory? category,
        SerialNumber? serialNumber,
        DateTimeOffset createdAt) : base(id)
    {
        OrganizationId = organizationId;
        InventoryCode = inventoryCode;
        Name = name;
        Category = category;
        SerialNumber = serialNumber;
        CreatedAt = createdAt;
    }

    public Guid OrganizationId { get; private set; }

    public InventoryCode InventoryCode { get; private set; } = null!;

    public AssetName Name { get; private set; } = null!;

    public AssetCategory? Category { get; private set; }

    public SerialNumber? SerialNumber { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public bool IsArchived => ArchivedAt is not null;

    public static Asset Register(
        Guid id,
        Guid organizationId,
        InventoryCode inventoryCode,
        AssetName name,
        AssetCategory? category,
        SerialNumber? serialNumber,
        DateTimeOffset createdAt) =>
        new(id, organizationId, inventoryCode, name, category, serialNumber, createdAt);

    /// <summary>Corrige les métadonnées. Un actif archivé reste modifiable, mais jamais prêtable.</summary>
    public void ChangeDetails(InventoryCode inventoryCode, AssetName name, AssetCategory? category, SerialNumber? serialNumber)
    {
        InventoryCode = inventoryCode;
        Name = name;
        Category = category;
        SerialNumber = serialNumber;
    }

    /// <summary>Archive l'actif (AS-03 : un actif prêté ne peut pas être archivé).</summary>
    public void Archive(bool isOnLoan, DateTimeOffset now)
    {
        if (IsArchived)
        {
            throw new BusinessRuleViolationException("ASSET_ALREADY_ARCHIVED", "Cet actif est déjà archivé.");
        }

        if (isOnLoan)
        {
            throw new BusinessRuleViolationException("ASSET_ON_LOAN", "Un actif prêté ne peut pas être archivé.");
        }

        ArchivedAt = now;
    }

    public AssetStatus StatusWith(bool isOnLoan) =>
        IsArchived ? AssetStatus.Archived : isOnLoan ? AssetStatus.Loaned : AssetStatus.Available;
}
