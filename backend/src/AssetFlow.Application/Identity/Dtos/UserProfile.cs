using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.Dtos;

public sealed record UserProfile(
    Guid Id,
    string Email,
    string DisplayName,
    Role Role,
    Guid OrganizationId,
    string OrganizationName);
