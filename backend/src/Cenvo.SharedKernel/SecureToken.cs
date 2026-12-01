using System.Security.Cryptography;

namespace Cenvo.SharedKernel;

/// <summary>Unguessable URL-safe secrets for links that grant access on their own (order tracking, table QR).</summary>
public static class SecureToken
{
    /// <summary>Length of <see cref="New"/>: 16 random bytes in base64url without padding.</summary>
    public const int Length = 22;

    /// <summary>128 random bits, URL-safe.</summary>
    public static string New() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
