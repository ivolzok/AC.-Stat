using MediatR;

namespace Backend.Application.Groups.Queries.GetMembers;

internal sealed class GetMembersHandler : IRequestHandler<GetMembersQuery, GetMembersResponse>
{
    public Task<GetMembersResponse> Handle(GetMembersQuery request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}