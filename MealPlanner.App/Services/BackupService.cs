using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;
using Newtonsoft.Json;
using MealPlanner.Core;

namespace MealPlanner.App.Services
{
    public class BackupService
    {
        private readonly ProfileStorage _storage;

        public BackupService(ProfileStorage storage)
        {
            _storage = storage;
        }

        public async Task<string> ExportAsync(string password)
        {
            var profile = await _storage.LoadProfileAsync();
            if (profile == null) throw new InvalidOperationException("Профиль пуст — нечего сохранять");

            string json = JsonConvert.SerializeObject(profile);
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            byte[] key = DeriveKey(password, salt);
            string enc = ProfileProtector.Encrypt(json, key);
            string payload = "MPB1." + Convert.ToBase64String(salt) + "." + enc;

            string name = "mealplanner-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".mpbackup";
            string path = Path.Combine(FileSystem.CacheDirectory, name);
            File.WriteAllText(path, payload);
            return path;
        }

        public async Task<UserProfile> ImportAsync(string path, string password)
        {
            string payload = await Task.Run(() => File.ReadAllText(path));
            var parts = payload.Split('.');
            if (parts.Length != 3 || parts[0] != "MPB1")
                throw new InvalidDataException("Это не файл копии MealPlanner");

            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] key = DeriveKey(password, salt);
            string json = ProfileProtector.Decrypt(parts[2], key);
            var profile = JsonConvert.DeserializeObject<UserProfile>(json);
            if (profile == null) throw new InvalidDataException("Копия повреждена");
            return profile;
        }

        private static byte[] DeriveKey(string password, byte[] salt)
        {
            using (var k = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256))
                return k.GetBytes(32);
        }
    }
}