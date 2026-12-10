using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Users.Commands.UpdateTestingAccount;

internal sealed class UpdateTestingAccountHandler : IRequestHandler<UpdateTestingAccountCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IUserLinkRepository _userLinkRepository;
    private readonly ISolutionRepository _solutionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTestingAccountHandler(
        IUserRepository userRepository,
        IUserLinkRepository userLinkRepository,
        ISolutionRepository solutionRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _userLinkRepository = userLinkRepository;
        _solutionRepository = solutionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateTestingAccountCommand request, CancellationToken ct)
    {
        var platform = UserCommandValidation.ParsePlatform(request.Platform);

        var link = request.Link?.Trim() ?? string.Empty;

        UserCommandValidation.ValidateAccountLink(platform, link);

        var user = await _userRepository.GetByIdAsync(request.CurrentUserId, ct);
        if (user is null)
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");

        var userLink = await _userLinkRepository.GetAsync(request.CurrentUserId, platform, ct);
        if (userLink is null)
        {
            userLink = new UserLink(request.CurrentUserId, platform, link);
            _userLinkRepository.Add(userLink, ct);
        }
        else
        {
            if (userLink.AccountLink == link) return;
            await RemoveSolutions(request.CurrentUserId, platform, ct);
            userLink.ChangeAccountLink(link);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task RemoveSolutions(int userId, PlatformType platform,  CancellationToken ct)
    {
        var solutions = await _solutionRepository.GetByUserAndPlatformAsync(
            userId, platform, ct);

        foreach (var solution in solutions)
        {
            ct.ThrowIfCancellationRequested();
            _solutionRepository.Remove(solution);
        }
    }
}
