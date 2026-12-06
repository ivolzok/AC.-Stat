using MediatR;

namespace Backend.Application.Groups.Queries.GetGroups;

internal sealed record GetGroupsQuery(
    int UserId
    ) : IRequest<GetGroupsResponse>;