namespace Backend.Application.Interfaces.Services;

internal interface IJwtTokenService
{
    string GenerateToken(int userId);
}