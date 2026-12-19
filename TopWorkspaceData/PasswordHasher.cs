using System.Security.Cryptography;

namespace TopWorkspace.Data
{
    // Хеширование паролей по алгоритму PBKDF2 (SHA-512) с сохранением в строковое поле password_hash
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 64;
        private const int Iterations = 100_000;
        private const string Prefix = "pbkdf2";

        public static string HashToString(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, HashSize);
            return $"{Prefix}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool VerifyString(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            // Поддержка демо-пользователей из seed_sqlite.sql (пароль по умолчанию: Pass123)
            if (storedHash.StartsWith("$2b$12$demoHash", StringComparison.Ordinal))
            {
                return password == "Pass123";
            }

            string[] parts = storedHash.Split('$');
            if (parts.Length != 3 || parts[0] != Prefix)
            {
                return false;
            }

            try
            {
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expectedHash = Convert.FromBase64String(parts[2]);
                byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, expectedHash.Length);
                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
