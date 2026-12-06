using Backend.Application.Groups.DTOs;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroup;

internal sealed class GetGroupHandler : IRequestHandler<GetGroupQuery, GroupDto>
{
    public Task<GroupDto> Handle(GetGroupQuery request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}