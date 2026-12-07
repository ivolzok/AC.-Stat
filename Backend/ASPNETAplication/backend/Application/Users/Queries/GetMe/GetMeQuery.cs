using Backend.Application.Users.DTOs;
using MediatR;

namespace Backend.Application.Users.Queries.GetMe;

internal sealed record GetMeQuery(
    int CurrentUserId
    ) : IRequest<CurrentUserDto>;