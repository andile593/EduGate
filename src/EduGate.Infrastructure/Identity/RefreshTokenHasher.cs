using System.Security.Cryptography;
using System.Text;

namespace EduGate.Infrastructure.Identity;

internal static class RefreshTokenHasher
{
    // 32 random bytes, base64url, so the token is safe in JSON and URLs.
    public static string NewRawToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // SHA-256 as 64 lowercase hex characters, matching char(64).
    public static string Hash(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
