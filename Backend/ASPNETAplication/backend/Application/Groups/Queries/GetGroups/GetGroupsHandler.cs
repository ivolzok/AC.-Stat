using MediatR;

namespace Backend.Application.Groups.Queries.GetGroups;

internal sealed class GetGroupsHandler : IRequestHandler<GetGroupsQuery, GetGroupsResponse>
{
    public Task<GetGroupsResponse> Handle(GetGroupsQuery request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}