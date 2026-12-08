using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public class CategoryService
    {
        private static readonly HashSet<int> FoodRoots = new HashSet<int>
        {
            5138, 5194, 5329, 4974, 5131, 5185, 5258,
            5150, 5309, 5034, 5199, 5091, 5160, 4996
        };

        public List<ApiCategory> Parse(string json)
        {
            var response = JsonConvert.DeserializeObject<CategoriesResponse>(json);
            return response != null && response.Categories != null
                ? response.Categories
                : new List<ApiCategory>();
        }

        public List<ApiCategory> GetFoodLeaves(List<ApiCategory> roots)
        {
            var result = new List<ApiCategory>();
            foreach (var root in roots.Where(r => FoodRoots.Contains(r.Id)))
                CollectLeaves(root, result);
            return result;
        }

        private void CollectLeaves(ApiCategory node, List<ApiCategory> result)
        {
            if (node.IsLeaf)
            {
                result.Add(node);
                return;
            }
            foreach (var child in node.Children)
                CollectLeaves(child, result);
        }
    }
}