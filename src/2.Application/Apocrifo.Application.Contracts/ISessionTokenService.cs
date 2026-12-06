namespace Apocrifo.Application.Contracts;

public interface ISessionTokenService
{
    string CreateToken();

    string HashToken(string token);
}
