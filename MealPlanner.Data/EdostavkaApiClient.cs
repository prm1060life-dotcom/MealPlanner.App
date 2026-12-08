using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public class EdostavkaApiClient
    {
        private static readonly HttpClient Http = CreateClient();
        private const string BaseUrl = "https://e-dostavka.by";
        private const int TimeoutSeconds = 20;

        private static HttpClient CreateClient()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip |
                                         System.Net.DecompressionMethods.Deflate
            };
            var client = new HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);
            client.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Linux; Android 13) AppleWebKit/537.36 Chrome/120 Mobile Safari/537.36");
            client.DefaultRequestHeaders.Add("Accept", "application/json, text/plain, */*");
            client.DefaultRequestHeaders.Add("Accept-Language", "ru-RU,ru;q=0.9");
            return client;
        }

        // Категории сайта → наши идентификаторы
        private static readonly Dictionary<string, string> CategoryMap =
            new Dictionary<string, string>
        {
            { "molochnye-produkty", "molochnye-produkty-yaytsa" },
            { "myaso-ptica", "myaso-ptitsa-ryba" },
            { "ryba-moreprodukty", "myaso-ptitsa-ryba" },
            { "krupy-makarony", "bakaleya" },
            { "ovoshchi-frukty", "ovoshchi-frukty-zelen" },
            { "yayca", "molochnye-produkty-yaytsa" },
            { "bakaleya", "bakaleya" },
            { "hleb-vypechka", "khleb-vypechka" },
            { "sladosti-sneki", "sladosti-sneki" }
        };

        public async Task<List<CachedProduct>> GetProductsAsync(string category)
        {
            var result = new List<CachedProduct>();
            if (string.IsNullOrWhiteSpace(category)) return result;

            string siteCategory;
            if (!CategoryMap.TryGetValue(category, out siteCategory))
                siteCategory = category;

            try
            {
                // Пробуем JSON API каталога
                string url = BaseUrl + "/catalog/" + siteCategory + "/?format=json";
                var response = await Http.GetAsync(url);
                if (!response.IsSuccessStatusCode) return result;

                string body = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(body)) return result;

                // Пытаемся разобрать как JSON
                if (body.TrimStart().StartsWith("{") || body.TrimStart().StartsWith("["))
                    ParseJson(body, category, result);
                else
                    ParseHtml(body, category, result);
            }
            catch
            {
                // сеть недоступна — возвращаем пустой список, кэш остаётся
            }

            return result;
        }

        private void ParseJson(string json, string category, List<CachedProduct> result)
        {
            try
            {
                var token = JToken.Parse(json);
                var items = FindItemsArray(token);
                if (items == null) return;

                foreach (var item in items)
                {
                    var product = ExtractProduct(item, category);
                    if (product != null) result.Add(product);
                }
            }
            catch { }
        }

        private JArray FindItemsArray(JToken root)
        {
            if (root is JArray arr) return arr;

            string[] paths = { "items", "products", "data", "results", "goods", "catalog" };
            foreach (var p in paths)
            {
                var t = root[p];
                if (t is JArray a) return a;
                if (t != null)
                {
                    var nested = FindItemsArray(t);
                    if (nested != null) return nested;
                }
            }
            return null;
        }

        private CachedProduct ExtractProduct(JToken item, string category)
        {
            try
            {
                string name = FirstString(item, "name", "title", "productName", "full_name");
                if (string.IsNullOrWhiteSpace(name)) return null;

                decimal price = FirstDecimal(item, "price", "current_price", "price_current", "cost");
                if (price <= 0) return null;

                double weight = FirstDouble(item, "weight", "weight_grams", "quantity", "amount");
                string unit = FirstString(item, "unit", "measure", "unit_name");

                // Если вес не указан — определяем из названия или единицы
                if (weight <= 0)
                    weight = GuessWeight(name, unit, price);

                if (weight <= 0) return null;

                decimal perKg = Math.Round(price / (decimal)(weight / 1000.0), 2);
                if (perKg <= 0 || perKg > 500) return null;   // фильтр аномалий

                return new CachedProduct
                {
                    Name = name.Trim(),
                    Canonical = IngredientNormalizer.Normalize(name),
                    Category = category,
                    Price = price,
                    PricePerKg = perKg,
                    WeightGrams = weight,
                    Unit = unit ?? "",
                    Url = FirstString(item, "url", "link", "slug") ?? "",
                    UpdatedAt = DateTime.Now
                };
            }
            catch { return null; }
        }

        private void ParseHtml(string html, string category, List<CachedProduct> result)
        {
            // Простой разбор карточек товаров без HTML-парсера
            try
            {
                int pos = 0;
                while (pos < html.Length)
                {
                    int nameStart = html.IndexOf("product__title", pos, StringComparison.OrdinalIgnoreCase);
                    if (nameStart < 0) break;

                    int nameOpen = html.IndexOf('>', nameStart);
                    if (nameOpen < 0) break;
                    int nameClose = html.IndexOf('<', nameOpen + 1);
                    if (nameClose < 0) break;

                    string name = System.Net.WebUtility.HtmlDecode(
                        html.Substring(nameOpen + 1, nameClose - nameOpen - 1)).Trim();

                    int priceStart = html.IndexOf("product__price", nameClose, StringComparison.OrdinalIgnoreCase);
                    if (priceStart < 0 || priceStart - nameClose > 2000) { pos = nameClose; continue; }

                    int priceOpen = html.IndexOf('>', priceStart);
                    if (priceOpen < 0) break;
                    int priceClose = html.IndexOf('<', priceOpen + 1);
                    if (priceClose < 0) break;

                    string priceText = html.Substring(priceOpen + 1, priceClose - priceOpen - 1);
                    decimal price = ParsePriceText(priceText);

                    if (!string.IsNullOrWhiteSpace(name) && price > 0)
                    {
                        double weight = GuessWeight(name, "", price);
                        if (weight > 0)
                        {
                            decimal perKg = Math.Round(price / (decimal)(weight / 1000.0), 2);
                            if (perKg > 0 && perKg <= 500)
                            {
                                result.Add(new CachedProduct
                                {
                                    Name = name,
                                    Canonical = IngredientNormalizer.Normalize(name),
                                    Category = category,
                                    Price = price,
                                    PricePerKg = perKg,
                                    WeightGrams = weight,
                                    UpdatedAt = DateTime.Now
                                });
                            }
                        }
                    }

                    pos = priceClose;
                }
            }
            catch { }
        }

        private static decimal ParsePriceText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            var chars = new List<char>();
            foreach (char c in text)
            {
                if (char.IsDigit(c)) chars.Add(c);
                else if (c == '.' || c == ',') chars.Add('.');
            }
            string clean = new string(chars.ToArray());
            decimal v;
            decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out v);
            return v;
        }

        // Определяем вес из названия товара
        private double GuessWeight(string name, string unit, decimal price)
        {
            if (string.IsNullOrWhiteSpace(name)) return 0;
            string low = name.ToLower();

            // ищем явное указание веса: "1 кг", "500 г", "0.5 л", "10 шт"
            var patterns = new[]
            {
                new { Suffix = "кг", Mult = 1000.0 },
                new { Suffix = "kg", Mult = 1000.0 },
                new { Suffix = "г", Mult = 1.0 },
                new { Suffix = "гр", Mult = 1.0 },
                new { Suffix = "g", Mult = 1.0 },
                new { Suffix = "мл", Mult = 1.0 },
                new { Suffix = "ml", Mult = 1.0 },
                new { Suffix = "л", Mult = 1000.0 },
                new { Suffix = "l", Mult = 1000.0 }
            };

            foreach (var pat in patterns)
            {
                int idx = low.LastIndexOf(pat.Suffix);
                if (idx <= 0) continue;

                // берём число перед суффиксом
                int end = idx;
                while (end > 0 && (low[end - 1] == ' ' || low[end - 1] == '\u00A0')) end--;
                int start = end;
                while (start > 0 && (char.IsDigit(low[start - 1]) || low[start - 1] == '.' || low[start - 1] == ','))
                    start--;

                if (start >= end) continue;
                string numStr = low.Substring(start, end - start).Replace(',', '.');
                double num;
                if (double.TryParse(numStr, NumberStyles.Any, CultureInfo.InvariantCulture, out num) && num > 0)
                {
                    double grams = num * pat.Mult;
                    if (grams >= 5 && grams <= 25000) return grams;
                }
            }

            // штучные товары
            if (low.Contains("шт") || low.Contains("яйц"))
            {
                if (low.Contains("яйц")) return 500;   // десяток ≈ 500 г
                return 100;
            }

            // типовые фасовки по категории продукта
            string canon = IngredientNormalizer.Normalize(name);
            switch (canon)
            {
                case "молоко":
                case "кефир":
                case "йогурт":
                    return 1000;
                case "сметана":
                    return 400;
                case "творог":
                    return 200;
                case "сыр":
                    return 200;
                case "масло сливочное":
                    return 180;
                case "сливки":
                    return 500;
                case "яйца":
                    return 500;
                case "мука":
                case "сахар":
                case "гречка":
                case "рис":
                case "макароны":
                case "овсяные хлопья":
                    return 1000;
                case "масло подсолнечное":
                case "масло оливковое":
                    return 1000;
                case "хлеб":
                    return 400;
                case "куриное филе":
                case "говядина":
                case "свинина":
                case "фарш":
                case "рыба":
                    return 1000;   // цена обычно за кг
                case "картофель":
                case "морковь":
                case "лук":
                case "капуста":
                case "свекла":
                case "тыква":
                    return 1000;
                case "помидор":
                case "огурец":
                case "перец":
                case "грибы":
                    return 1000;
                case "яблоко":
                case "банан":
                case "груша":
                case "апельсин":
                    return 1000;
                case "томатная паста":
                    return 500;
                case "соль":
                    return 1000;
                default:
                    // если цена похожа на цену за кг — считаем что 1 кг
                    if (price > 0 && price < 100) return 1000;
                    return 0;
            }
        }

        private static string FirstString(JToken item, params string[] keys)
        {
            foreach (var k in keys)
            {
                var t = item[k];
                if (t != null && t.Type != JTokenType.Null)
                {
                    string s = t.ToString();
                    if (!string.IsNullOrWhiteSpace(s)) return s;
                }
            }
            return null;
        }

        private static decimal FirstDecimal(JToken item, params string[] keys)
        {
            foreach (var k in keys)
            {
                var t = item[k];
                if (t == null || t.Type == JTokenType.Null) continue;
                decimal v;
                string s = t.ToString().Replace(',', '.');
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v) && v > 0)
                    return v;
            }
            return 0;
        }

        private static double FirstDouble(JToken item, params string[] keys)
        {
            foreach (var k in keys)
            {
                var t = item[k];
                if (t == null || t.Type == JTokenType.Null) continue;
                double v;
                string s = t.ToString().Replace(',', '.');
                if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v) && v > 0)
                    return v;
            }
            return 0;
        }
    }
}