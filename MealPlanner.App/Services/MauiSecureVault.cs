using System.Threading.Tasks;
using MealPlanner.Core;

namespace MealPlanner.App.Services
{
    public class MauiSecureVault : ISecureVault
    {
        public Task SaveAsync(string key, string value)
        {
            return SecureStorage.Default.SetAsync(key, value);
        }

        public async Task<string> GetAsync(string key)
        {
            try
            {
                return await SecureStorage.Default.GetAsync(key);
            }
            catch
            {
                // Фолбэк: Preferences (не шифруется, но работает на эмуляторе)
                return Preferences.Default.Get(key, (string)null);
            }
        }

        public Task RemoveAsync(string key)
        {
            SecureStorage.Default.Remove(key);
            Preferences.Default.Remove(key);
            return Task.CompletedTask;
        }

        public Task ClearAllAsync()
        {
            SecureStorage.Default.RemoveAll();
            Preferences.Default.Clear();
            return Task.CompletedTask;
        }
    }
}