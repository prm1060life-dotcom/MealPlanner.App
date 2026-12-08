using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MealPlanner.Core
{
    public static class ProfileProtector
    {
        public static string Encrypt(string plainText, byte[] key)
        {
            if (key == null || key.Length != 32)
                throw new ArgumentException("Нужен ключ 32 байта");

            byte[] encKey = new byte[16];
            byte[] macKey = new byte[16];
            Buffer.BlockCopy(key, 0, encKey, 0, 16);
            Buffer.BlockCopy(key, 16, macKey, 0, 16);

            using (var aes = Aes.Create())
            {
                aes.Key = encKey;
                aes.GenerateIV();
                byte[] cipher;
                using (var ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, 16);
                    using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        byte[] data = Encoding.UTF8.GetBytes(plainText);
                        cs.Write(data, 0, data.Length);
                        cs.FlushFinalBlock();
                    }
                    cipher = ms.ToArray();
                }
                using (var hmac = new HMACSHA256(macKey))
                {
                    byte[] tag = hmac.ComputeHash(cipher);
                    byte[] result = new byte[cipher.Length + 32];
                    Buffer.BlockCopy(cipher, 0, result, 0, cipher.Length);
                    Buffer.BlockCopy(tag, 0, result, cipher.Length, 32);
                    return Convert.ToBase64String(result);
                }
            }
        }

        public static string Decrypt(string protectedText, byte[] key)
        {
            byte[] all = Convert.FromBase64String(protectedText);
            if (all.Length < 48) throw new CryptographicException("Повреждённые данные");

            byte[] encKey = new byte[16];
            byte[] macKey = new byte[16];
            Buffer.BlockCopy(key, 0, encKey, 0, 16);
            Buffer.BlockCopy(key, 16, macKey, 0, 16);

            byte[] cipher = new byte[all.Length - 32];
            byte[] tag = new byte[32];
            Buffer.BlockCopy(all, 0, cipher, 0, cipher.Length);
            Buffer.BlockCopy(all, cipher.Length, tag, 0, 32);

            using (var hmac = new HMACSHA256(macKey))
            {
                byte[] expected = hmac.ComputeHash(cipher);
                bool ok = true;
                for (int i = 0; i < 32; i++) ok &= expected[i] == tag[i];
                if (!ok) throw new CryptographicException("Данные изменены");
            }

            using (var aes = Aes.Create())
            {
                aes.Key = encKey;
                byte[] iv = new byte[16];
                Buffer.BlockCopy(cipher, 0, iv, 0, 16);
                aes.IV = iv;
                using (var ms = new MemoryStream(cipher, 16, cipher.Length - 16))
                using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (var reader = new StreamReader(cs, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        public static byte[] GenerateKey()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] key = new byte[32];
                rng.GetBytes(key);
                return key;
            }
        }
    }
}