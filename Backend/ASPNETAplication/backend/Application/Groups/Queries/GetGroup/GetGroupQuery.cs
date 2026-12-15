using Backend.Application.Groups.DTOs;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroup;

internal sealed record GetGroupQuery(
    int UserId,
    int GroupId
    ) : IRequest<GroupDto>;