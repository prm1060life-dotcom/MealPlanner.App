using System.Collections.Generic;
using Newtonsoft.Json;

namespace MealPlanner.Core
{
    public class ApiCategory
    {
        [JsonProperty("categoryListId")]
        public int Id { get; set; }

        [JsonProperty("categoryListName")]
        public string Name { get; set; }

        [JsonProperty("parentId")]
        public int? ParentId { get; set; }

        [JsonProperty("image")]
        public string Image { get; set; }

        [JsonProperty("categories")]
        public List<ApiCategory> Children { get; set; } = new List<ApiCategory>();

        [JsonIgnore]
        public bool IsLeaf
        {
            get { return Children == null || Children.Count == 0; }
        }
    }

    public class CategoriesResponse
    {
        [JsonProperty("categories")]
        public List<ApiCategory> Categories { get; set; }
    }
}