using Backend.Application.Users.DTOs;
using MediatR;

namespace Backend.Application.Users.Queries.GetUser;

internal sealed record GetUserQuery(
    int UserId
    ) : IRequest<UserDto>;