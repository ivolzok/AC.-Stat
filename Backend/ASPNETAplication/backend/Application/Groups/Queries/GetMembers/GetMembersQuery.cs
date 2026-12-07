using Backend.Application.Groups.DTOs;
using MediatR;

namespace Backend.Application.Groups.Queries.GetMembers;

internal sealed record GetMembersQuery(
    int UserId,
    int GroupId
    ) : IRequest<IReadOnlyList<MemberDto>>;