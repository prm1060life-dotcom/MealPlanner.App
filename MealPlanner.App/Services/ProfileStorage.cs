using System;
using System.Threading.Tasks;
using MealPlanner.Core;
using MealPlanner.Data;
using Newtonsoft.Json;

namespace MealPlanner.App.Services
{
    public class ProfileStorage
    {
        private const string KeyName = "profile_key";
        private const string ProfileName = "user_profile";
        private const string ConsentName = "consent_given";

        private readonly ISecureVault _vault;

        public ProfileStorage(ISecureVault vault)
        {
            _vault = vault;
        }

        private async Task<byte[]> GetOrCreateKeyAsync()
        {
            string keyB64 = await _vault.GetAsync(KeyName);
            if (keyB64 == null)
            {
                keyB64 = Convert.ToBase64String(ProfileProtector.GenerateKey());
                await _vault.SaveAsync(KeyName, keyB64);
            }
            return Convert.FromBase64String(keyB64);
        }

        public async Task SaveProfileAsync(UserProfile profile)
        {
            byte[] key = await GetOrCreateKeyAsync();
            string json = JsonConvert.SerializeObject(profile);
            string encrypted = ProfileProtector.Encrypt(json, key);
            await _vault.SaveAsync(ProfileName, encrypted);
            RecipeRepository.SetCustomRecipes(profile != null ? profile.CustomRecipes : null);
        }

        public async Task<UserProfile> LoadProfileAsync()
        {
            string stored = await _vault.GetAsync(ProfileName);
            if (stored == null) return null;
            byte[] key = await GetOrCreateKeyAsync();
            string json = ProfileProtector.Decrypt(stored, key);
            var profile = JsonConvert.DeserializeObject<UserProfile>(json);
            RecipeRepository.SetCustomRecipes(profile != null ? profile.CustomRecipes : null);
            return profile;
        }

        public async Task<bool> HasConsentAsync()
        {
            string value = await _vault.GetAsync(ConsentName);
            return value == "true";
        }

        public Task GiveConsentAsync()
        {
            return _vault.SaveAsync(ConsentName, "true");
        }

        public Task DeleteAllAsync()
        {
            return _vault.ClearAllAsync();
        }
    }
}