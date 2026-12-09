using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.DTOs;
using MediatR;

namespace Backend.Application.Users.Queries.GetTestingAccounts;

internal sealed class GetTestingAccountsHandler 
    : IRequestHandler<GetTestingAccountsQuery, IReadOnlyList<TestingAccountDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserLinkRepository _userLinkRepository;

    public GetTestingAccountsHandler(IUserRepository userRepository, IUserLinkRepository userLinkRepository)
    {
        _userRepository = userRepository;
        _userLinkRepository = userLinkRepository;
    }

    public async Task<IReadOnlyList<TestingAccountDto>> Handle(
        GetTestingAccountsQuery request,
        CancellationToken ct)
    {
        if (!await _userRepository.ExistsByIdAsync(request.CurrentUserId, ct))
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");
        
        var links = await _userLinkRepository.GetByUserIdAsync(request.CurrentUserId, ct);

        return links.Select(link => new TestingAccountDto(
                link.Platform.ToString().ToLowerInvariant(),
                link.AccountLink))
            .ToList();
    }
}