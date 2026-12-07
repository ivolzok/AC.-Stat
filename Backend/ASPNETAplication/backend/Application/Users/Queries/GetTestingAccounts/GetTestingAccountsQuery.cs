using Backend.Application.Users.DTOs;
using MediatR;

namespace Backend.Application.Users.Queries.GetTestingAccounts;

internal sealed record GetTestingAccountsQuery(
    int CurrentUserId
    ) : IRequest<IReadOnlyList<TestingAccountDto>>;