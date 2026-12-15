using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Users;
using MediatR;

namespace Backend.Application.Users.Commands.SendConfirmationCode;

internal sealed class SendConfirmationCodeHandler : IRequestHandler<SendConfirmationCodeCommand>
{
    private readonly IPendingRegistrationRepository _registrationRepository;
    private readonly IConfirmationCodeService _confirmationCodeService;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public SendConfirmationCodeHandler(
        IPendingRegistrationRepository registrationRepository,
        IConfirmationCodeService confirmationCodeService,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _registrationRepository = registrationRepository;
        _confirmationCodeService = confirmationCodeService;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(SendConfirmationCodeCommand request, CancellationToken ct)
    {
        var email = UserCommandValidation.NormalizeEmail(request.Email);

        var registration = await _registrationRepository.GetByEmailAsync(email, ct);
        var now = DateTime.UtcNow;

        if (registration is null || registration.IsExpired(now))
            throw new RequestException(RequestError.NotFound, "Незавершённая регистрация не найдена");

        if (!registration.CanSendCode(now))
        {
            var availableAt = registration.LastCodeSentAt!.Value
                .AddSeconds(PendingRegistration.CodeSendIntervalSeconds);

            var seconds = Math.Max(
                0,
                (int)Math.Ceiling((availableAt - now).TotalSeconds));

            throw new RequestException(
                RequestError.TooManyRequests,
                $"Повторная отправка кода доступна через {seconds} секунд",
                title: "Слишком частая отправка кода подтверждения",
                retryAfterSeconds: seconds);
        }

        var code = _confirmationCodeService.GenerateCode();

        var codeHash = _confirmationCodeService.Hash(email, code);

        registration.SetConfirmationCode(codeHash, now);

        await _unitOfWork.SaveChangesAsync(ct);

        await _emailService.SendConfirmationCodeAsync(email, code, ct);
    }
}