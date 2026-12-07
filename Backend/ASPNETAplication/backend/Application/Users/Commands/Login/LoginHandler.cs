using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using MediatR;

namespace Backend.Application.Users.Commands.Login;

internal sealed class LoginHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IUnitOfWork _unitOfWork;

    public LoginHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _unitOfWork = unitOfWork;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        var email = UserCommandValidation.NormalizeEmail(request.Email);

        UserCommandValidation.ValidatePassword(request.Password);

        var user = await _userRepository.GetByEmailAsync(email, ct);

        if (user is null ||
            !_passwordHasher.Verify(request.Password, user.PasswordHash))
            throw new RequestException(RequestError.Unauthorized, "Неверный логин или пароль");

        user.UpdateActivityDate(DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync(ct);

        var token = _jwtTokenService.GenerateToken(user.Id);

        return new LoginResponse("Успешный вход", token);
    }
}