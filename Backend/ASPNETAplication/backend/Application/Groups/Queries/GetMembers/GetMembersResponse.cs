using Backend.Application.Groups.DTOs;

namespace Backend.Application.Groups.Queries.GetMembers;

internal sealed record GetMembersResponse(
    IReadOnlyList<MemberDto> Members
);