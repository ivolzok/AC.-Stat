using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Users;
using MediatR;

namespace Backend.Application.Users.Commands.ConfirmRegistration;

internal sealed class ConfirmRegistrationHandler : IRequestHandler<ConfirmRegistrationCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPendingRegistrationRepository _registrationRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IConfirmationCodeService _confirmationCodeService;
    private readonly IUnitOfWork _unitOfWork;

    public ConfirmRegistrationHandler(
        IUserRepository userRepository,
        IPendingRegistrationRepository registrationRepository,
        IPasswordHasher passwordHasher,
        IConfirmationCodeService confirmationCodeService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _registrationRepository = registrationRepository;
        _passwordHasher = passwordHasher;
        _confirmationCodeService = confirmationCodeService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ConfirmRegistrationCommand request, CancellationToken ct)
    {
        var email = UserCommandValidation.NormalizeEmail(request.Email);
        UserCommandValidation.ValidatePassword(request.Password);
        UserCommandValidation.ValidateConfirmationCode(request.Code);

        if (await _userRepository.ExistsByEmailAsync(email, ct))
            throw new RequestException(RequestError.Conflict, "Аккаунт с этой почтой уже существует");

        var registration = await _registrationRepository.GetByEmailAsync(email, ct);
        var now = DateTime.UtcNow;

        if (registration is null || registration.IsExpired(now))
            throw new RequestException(RequestError.NotFound, "Незавершённая регистрация не найдена");

        var codeHash = registration.ConfirmationCodeHash;
        if (codeHash is null)
            throw new RequestException(RequestError.Validation, "Код подтверждения не был отправлен");

        if (registration.IsCodeExpired(now))
            throw new RequestException(RequestError.Gone, "Срок годности кода истек");

        var isPasswordValid = _passwordHasher.Verify(request.Password, registration.PasswordHash);

        var isCodeValid = _confirmationCodeService.Verify(
            email,
            request.Code,
            codeHash);

        if (!isPasswordValid || !isCodeValid)
            throw new RequestException(RequestError.Validation, "Неверный пароль или код подтверждения");

        var user = new User(registration.Email, registration.PasswordHash);

        _userRepository.Add(user, ct);

        _registrationRepository.Remove(registration);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}