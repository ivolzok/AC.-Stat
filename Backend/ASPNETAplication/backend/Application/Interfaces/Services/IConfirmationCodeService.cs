namespace Backend.Application.Interfaces.Services;

internal interface IConfirmationCodeService
{
    int GenerateCode();

    string Hash(string email, int code);

    bool Verify(string email, int code, string codeHash);
}