using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Users;
using MediatR;

namespace Backend.Application.Users.Commands.Register;

internal sealed class RegisterHandler : IRequestHandler<RegisterCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPendingRegistrationRepository _registrationRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterHandler(
        IUserRepository userRepository,
        IPendingRegistrationRepository registrationRepository,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _registrationRepository = registrationRepository;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(RegisterCommand request, CancellationToken ct)
    {
        var email = UserCommandValidation.NormalizeEmail(request.Email);

        UserCommandValidation.ValidateRegistrationPassword(request.Password);

        if (await _userRepository.ExistsByEmailAsync(email, ct))
            throw new RequestException(RequestError.Conflict, "Аккаунт с этой почтой уже существует");

        var passwordHash = _passwordHasher.Hash(request.Password);

        var registration = await _registrationRepository.GetByEmailAsync(email, ct);

        if (registration is null)
        {
            registration = new PendingRegistration(email, passwordHash);

            _registrationRepository.Add(registration, ct);
        }
        else
        {
            registration.Restart(passwordHash);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }
}