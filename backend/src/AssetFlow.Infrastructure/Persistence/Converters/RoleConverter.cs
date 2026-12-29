using AssetFlow.Domain.Identity;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AssetFlow.Infrastructure.Persistence.Converters;

/// <summary>Stocke le rôle en MAJUSCULES (MEMBER, MANAGER, ADMIN), conformément au schéma de la spécification.</summary>
internal sealed class RoleConverter()
    : ValueConverter<Role, string>(
        role => role.ToString().ToUpperInvariant(),
        value => Enum.Parse<Role>(value, ignoreCase: true));
