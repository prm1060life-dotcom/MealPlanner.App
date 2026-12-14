using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public class EdostavkaApiClient
    {
        private static readonly HttpClient Http = new HttpClient();

        // === ИСТОЧНИК 1: KORZINA.BY (Основной, стабильный) ===
        private const string KorzinaApiUrl = "https://korzina.by/api/v1/products";

        // === ИСТОЧНИК 2: EDOSTAVKA.BY (Резервный, требует куки) ===
        private const string EdostavkaUrl = "https://e-dostavka.by";
        private string _edostavkaCookies = ""; // Сюда вставишь куки один раз

        public async Task<List<CachedProduct>> GetProductsAsync(string category)
        {
            var result = new List<CachedProduct>();

            // 1. Пытаемся Korzina.by (быстро, без куки)
            try
            {
                var korzinaItems = await FetchFromKorzina(category);
                if (korzinaItems.Count > 0) return korzinaItems;
            }
            catch { }

            // 2. Если не вышло — пробуем Edostavka (если есть куки)
            if (!string.IsNullOrEmpty(_edostavkaCookies))
            {
                try
                {
                    var edostavkaItems = await FetchFromEdostavka(category);
                    if (edostavkaItems.Count > 0) return edostavkaItems;
                }
                catch { }
            }

            // 3. Если всё упало — возвращаем пустой список (цены будут из кэша SQLite)
            return result;
        }

        // --- МЕТОД 1: KORZINA.BY ---
        private async Task<List<CachedProduct>> FetchFromKorzina(string category)
        {
            var result = new List<CachedProduct>();

            // Маппинг категорий для Korzina
            string catId = GetKorzinaCategoryId(category);
            if (catId == null) return result;

            // API Korzina (пример запроса)
            string url = $"https://korzina.by/api/v1/products?category_id={catId}&limit=50";
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent", "MealPlannerApp/1.0");

            var response = await Http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return result;

            string json = await response.Content.ReadAsStringAsync();
            var root = JObject.Parse(json);
            var items = root["data"] as JArray;

            if (items != null)
            {
                foreach (var item in items)
                {
                    string name = item["name"]?.ToString();
                    decimal price = (decimal)(item["price"] ?? 0);
                    double weight = (double)(item["weight"] ?? 0); // в кг

                    if (string.IsNullOrEmpty(name) || price <= 0 || weight <= 0) continue;

                    double grams = weight * 1000;
                    decimal perKg = Math.Round(price / (decimal)(grams / 1000.0), 2);

                    result.Add(new CachedProduct
                    {
                        Name = name,
                        Canonical = IngredientNormalizer.Normalize(name),
                        Category = category,
                        Price = price,
                        PricePerKg = perKg,
                        WeightGrams = grams,
                        Unit = "кг",
                        UpdatedAt = DateTime.Now
                    });
                }
            }
            return result;
        }

        private string GetKorzinaCategoryId(string category)
        {
            // Примерные ID категорий Korzina (нужно будет уточнить, но это база)
            if (category.Contains("molok")) return "12"; // Молочные
            if (category.Contains("myas")) return "15";  // Мясо
            if (category.Contains("ovosh")) return "20"; // Овощи
            if (category.Contains("bakal")) return "5";  // Бакалея
            return null;
        }

        // --- МЕТОД 2: EDOSTAVKA.BY (С КУКИ) ---
        private async Task<List<CachedProduct>> FetchFromEdostavka(string category)
        {
            var result = new List<CachedProduct>();

            // Используем ID категорий из твоего файла
            string catId = GetEdostavkaCategoryId(category);
            if (catId == null) return result;

            string url = $"{EdostavkaUrl}/category/{catId}";
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            request.Headers.Add("Cookie", _edostavkaCookies); // <-- Куки здесь

            var response = await Http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return result;

            string html = await response.Content.ReadAsStringAsync();

            // Парсим __NEXT_DATA__
            var match = Regex.Match(html, @"<script id=""__NEXT_DATA__"" type=""application/json"">(.*?)</script>", RegexOptions.Singleline);
            if (!match.Success) return result;

            var root = JObject.Parse(match.Groups[1].Value);
            var products = FindToken(root, "products") as JArray;

            if (products != null)
            {
                foreach (var p in products)
                {
                    string name = p["productName"]?.ToString();
                    var priceObj = p["price"];
                    decimal price = (decimal)(priceObj?["discountedPrice"] ?? priceObj?["basePrice"] ?? 0);

                    double weight = 0;
                    var props = p["previewProperties"] as JArray;
                    if (props != null)
                    {
                        foreach (var prop in props)
                        {
                            if (prop["propertyName"]?.ToString() == "Вес, гр")
                            {
                                var val = prop["propertyValue"]?[0]?.ToString();
                                if (double.TryParse(val, out double w)) weight = w;
                            }
                        }
                    }

                    if (string.IsNullOrEmpty(name) || price <= 0 || weight <= 0) continue;

                    decimal perKg = Math.Round(price / (decimal)(weight / 1000.0), 2);

                    result.Add(new CachedProduct
                    {
                        Name = name.Replace("\u00ad", ""),
                        Canonical = IngredientNormalizer.Normalize(name),
                        Category = category,
                        Price = price,
                        PricePerKg = perKg,
                        WeightGrams = weight,
                        Unit = "г",
                        UpdatedAt = DateTime.Now
                    });
                }
            }
            return result;
        }

        private string GetEdostavkaCategoryId(string category)
        {
            if (category.Contains("maslo")) return "5042";
            if (category.Contains("molok")) return "5194";
            if (category.Contains("myas")) return "5186";
            if (category.Contains("ovosh")) return "5138";
            if (category.Contains("bakal")) return "5034";
            return null;
        }

        private JToken FindToken(JToken token, string propertyName)
        {
            if (token.Type == JTokenType.Object)
            {
                var prop = token[propertyName];
                if (prop != null) return prop;
                foreach (var child in token.Children())
                {
                    var found = FindToken(child, propertyName);
                    if (found != null) return found;
                }
            }
            else if (token.Type == JTokenType.Array)
            {
                foreach (var child in token.Children())
                {
                    var found = FindToken(child, propertyName);
                    if (found != null) return found;
                }
            }
            return null;
        }
    }
}