using Backend.Application.Groups.DTOs;

namespace Backend.Application.Groups.Queries.GetGroups;

internal sealed record GetGroupsResponse(
    IReadOnlyList<GroupDto> Groups
);