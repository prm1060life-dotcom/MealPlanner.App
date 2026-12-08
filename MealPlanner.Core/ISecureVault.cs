using System.Threading.Tasks;

namespace MealPlanner.Core
{
    public interface ISecureVault
    {
        Task SaveAsync(string key, string value);
        Task<string> GetAsync(string key);
        Task RemoveAsync(string key);
        Task ClearAllAsync();
    }
}