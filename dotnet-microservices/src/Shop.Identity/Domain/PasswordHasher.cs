using System.Security.Cryptography;

namespace Shop.Identity.Domain;

/// <summary>
/// PBKDF2-HMAC-SHA256 со случайной солью. Формат хранения: "v1.итерации.соль.хэш" (base64).
/// Параметры лежат в самой строке, поэтому число итераций можно повысить: старые хэши продолжат проверяться.
/// </summary>
public static class PasswordHasher
{
    public const int DefaultIterations = 210_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;

    public static string Hash(string password, int iterations = DefaultIterations)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashBytes);
        return $"v1.{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iterations) || iterations < 1)
            return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);   // сравнение за постоянное время
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static bool NeedsRehash(string stored) =>
        !stored.StartsWith("v1.") || !int.TryParse(stored.Split('.')[1], out var n) || n < DefaultIterations;
}

public static class Credentials
{
    public const int MinPasswordLength = 8;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string? Validate(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Trim().Length > 200 || email.Trim().StartsWith('@') || email.Trim().EndsWith('@'))
            return "Некорректный email";
        if (password is null || password.Length < MinPasswordLength)
            return $"Пароль короче {MinPasswordLength} символов";
        if (password.Length > 200)
            return "Пароль слишком длинный";
        return null;
    }
}
