using Backend.Application.Groups.DTOs;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroups;

internal sealed record GetGroupsQuery(
    int UserId
    ) : IRequest<IReadOnlyList<GroupDto>>;