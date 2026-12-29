using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.Dtos;

public sealed record MemberDto(Guid UserId, string Email, string DisplayName, Role Role, DateTimeOffset JoinedAt);
