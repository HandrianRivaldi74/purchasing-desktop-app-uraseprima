using System;
using System.Security.Cryptography;
using System.Text;

namespace PurchasingUP.Core
{
    public static class PasswordHelper
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 10000;
        private const string Prefix = "PBKDF2";

        public static string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
                throw new ArgumentException("Password tidak boleh kosong.", nameof(plainPassword));

            byte[] salt = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] key = pbkdf2.GetBytes(KeySize);
                return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
            }
        }

        public static bool VerifyPassword(string plainPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(storedHash))
                return false;

            if (storedHash.StartsWith(Prefix + "$", StringComparison.Ordinal))
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 4) return false;
                if (!int.TryParse(parts[1], out int iterations) || iterations <= 0) return false;

                try
                {
                    byte[] salt = Convert.FromBase64String(parts[2]);
                    byte[] expectedKey = Convert.FromBase64String(parts[3]);

                    using (var pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, iterations, HashAlgorithmName.SHA256))
                    {
                        byte[] actualKey = pbkdf2.GetBytes(expectedKey.Length);
                        return FixedTimeEquals(actualKey, expectedKey);
                    }
                }
                catch
                {
                    return false;
                }
            }

            // Fallback SHA-256 hex bila suatu saat ada migrasi user lama
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(plainPassword));
                var hex = BitConverter.ToString(bytes).Replace("-", string.Empty);
                return string.Equals(hex, storedHash.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
