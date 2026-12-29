using AssetFlow.Domain.Common;

namespace AssetFlow.Domain.Inventory;

/// <summary>Numéro de série facultatif du fabricant.</summary>
public sealed record SerialNumber
{
    private SerialNumber(string value) => Value = value;

    public string Value { get; }

    /// <summary>Renvoie null si le numéro de série est absent ou vide.</summary>
    public static SerialNumber? Create(string? raw) =>
        TextRules.Optional(raw, "serialNumber", "Le numéro de série", 128) is { } value
            ? new SerialNumber(value)
            : null;
}
