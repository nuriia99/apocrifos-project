using System.Security.Cryptography;
using System.Text;

using Apocrifo.Application.Contracts;

namespace Apocrifo.Application.Impl;

public sealed class SessionTokenService : ISessionTokenService
{
    private const int TokenBytes = 32;

    public string CreateToken()
    {
        return Encode(RandomNumberGenerator.GetBytes(TokenBytes));
    }

    public string HashToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string Encode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
