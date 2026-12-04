using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Maqasa.Domain.Entities;

namespace Maqasa.Infrastructure.Services;

public sealed class AuthService
{
    // Stable development signing key; in production override via configuration
    private static readonly byte[] SigningKey =
        SHA256.HashData(Encoding.UTF8.GetBytes("NVU-Maqasa-Phase1-SecretKey-2026"));

    public string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expectedHash = Convert.FromBase64String(parts[1]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    public string CreateToken(AppUser user)
    {
        var payload = new TokenPayload(
            user.Id,
            user.Username,
            user.FullName,
            user.Role,
            DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds());

        var payloadJson = JsonSerializer.Serialize(payload);
        var payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var sig = HMACSHA256.HashData(SigningKey, Encoding.UTF8.GetBytes(payloadB64));
        return $"{payloadB64}.{Base64UrlEncode(sig)}";
    }

    public TokenPayload? ValidateToken(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 2) return null;

            var sig = Base64UrlDecode(parts[1]);
            var expectedSig = HMACSHA256.HashData(SigningKey, Encoding.UTF8.GetBytes(parts[0]));
            if (!CryptographicOperations.FixedTimeEquals(sig, expectedSig)) return null;

            var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(parts[0]));
            var payload = JsonSerializer.Deserialize<TokenPayload>(payloadJson);
            if (payload is null || payload.Exp < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                return null;

            return payload;
        }
        catch
        {
            return null;
        }
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}

public sealed record TokenPayload(int UserId, string Username, string FullName, string Role, long Exp);
