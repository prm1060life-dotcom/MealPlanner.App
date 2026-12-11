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
        private static readonly HttpClient Http = CreateClient();
        private const string BaseUrl = "https://e-dostavka.by";
        private const int TimeoutSeconds = 15;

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
                "Mozilla/5.0 (Linux; Android 13) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Mobile Safari/537.36");
            client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
            client.DefaultRequestHeaders.Add("Accept-Language", "ru-RU,ru;q=0.9,en-US;q=0.8,en;q=0.7");
            return client;
        }

        // Карта категорий сайта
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
                // Пробуем API каталога
                string url = BaseUrl + "/catalog/" + siteCategory + "/";
                var response = await Http.GetAsync(url);
                if (!response.IsSuccessStatusCode) return result;

                string body = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(body)) return result;

                // 1. Пытаемся найти JSON внутри HTML (window.__INITIAL_STATE__ или data-products)
                if (!TryParseJsonFromHtml(body, category, result))
                {
                    // 2. Если JSON нет — парсим HTML тегами
                    ParseHtml(body, category, result);
                }
            }
            catch
            {
                // Сеть недоступна — возвращаем пустой список
            }

            return result;
        }

        // Поиск JSON-блоков с товарами внутри HTML
        private bool TryParseJsonFromHtml(string html, string category, List<CachedProduct> result)
        {
            try
            {
                // Ищем паттерны типа window.data = [...] или "products": [...]
                // Часто сайты кладут данные в script type="application/json" или в переменную

                // Вариант 1: ищем массив объектов с price
                var matches = Regex.Matches(html, @"\{[^{}]*""price""[^{}]*\}", RegexOptions.Singleline);
                if (matches.Count == 0) return false;

                foreach (Match m in matches)
                {
                    try
                    {
                        // Оборачиваем в скобки если это фрагмент
                        string json = m.Value;
                        if (!json.StartsWith("{")) json = "{" + json;
                        if (!json.EndsWith("}")) json = json + "}";

                        // Иногда regex захватывает лишнее, пробуем распарсить
                        var item = JObject.Parse(json);
                        var product = ExtractProduct(item, category);
                        if (product != null) result.Add(product);
                    }
                    catch { }
                }

                return result.Count > 0;
            }
            catch { return false; }
        }

        private CachedProduct ExtractProduct(JToken item, string category)
        {
            try
            {
                string name = FirstString(item, "name", "title", "productName", "full_name", "header");
                if (string.IsNullOrWhiteSpace(name)) return null;

                // Цена может быть числом или строкой "12.50"
                decimal price = FirstDecimal(item, "price", "current_price", "price_current", "cost", "value");
                if (price <= 0) return null;

                double weight = FirstDouble(item, "weight", "weight_grams", "quantity", "amount", "volume");
                string unit = FirstString(item, "unit", "measure", "unit_name", "ed_izm");

                if (weight <= 0)
                    weight = GuessWeight(name, unit, price);

                if (weight <= 0) return null;

                decimal perKg = Math.Round(price / (decimal)(weight / 1000.0), 2);
                if (perKg <= 0 || perKg > 500) return null;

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
            try
            {
                // Универсальный парсер карточек товаров
                // Ищем блоки с ценой и названием рядом

                // Паттерн для цены: > 12.50 < или > 12,50 <
                var priceRegex = new Regex(@">\s*(\d{1,4})[.,](\d{2})\s*<", RegexOptions.Compiled);
                var matches = priceRegex.Matches(html);

                foreach (Match m in matches)
                {
                    int pos = m.Index;

                    // Ищем название назад от цены (в пределах 1000 символов)
                    int searchStart = Math.Max(0, pos - 1000);
                    string chunk = html.Substring(searchStart, pos - searchStart);

                    // Ищем alt="..." или title="..." или текст внутри тега
                    var nameMatch = Regex.Match(chunk, @"(?:alt|title)\s*=\s*""([^""]+)""", RegexOptions.RightToLeft);
                    if (!nameMatch.Success)
                    {
                        // Или просто текст между > и <
                        nameMatch = Regex.Match(chunk, @">\s*([^<]{5,60})\s*<", RegexOptions.RightToLeft);
                    }

                    if (nameMatch.Success)
                    {
                        string name = System.Net.WebUtility.HtmlDecode(nameMatch.Groups[1].Value).Trim();
                        // Очистка от мусора
                        if (name.Contains("<") || name.Length < 3) continue;

                        decimal price;
                        string priceStr = m.Groups[1].Value + "." + m.Groups[2].Value;
                        if (!decimal.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out price)) continue;

                        double weight = GuessWeight(name, "", price);
                        if (weight > 0)
                        {
                            decimal perKg = Math.Round(price / (decimal)(weight / 1000.0), 2);
                            if (perKg > 0 && perKg <= 500)
                            {
                                // Дедупликация по имени в рамках одного запроса
                                if (!result.Any(p => p.Name == name))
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
                    }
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

        private double GuessWeight(string name, string unit, decimal price)
        {
            if (string.IsNullOrWhiteSpace(name)) return 0;
            string low = name.ToLower();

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

            if (low.Contains("шт") || low.Contains("яйц"))
            {
                if (low.Contains("яйц")) return 500;
                return 100;
            }

            string canon = IngredientNormalizer.Normalize(name);
            switch (canon)
            {
                case "молоко": case "кефир": case "йогурт": return 1000;
                case "сметана": return 400;
                case "творог": return 200;
                case "сыр": return 200;
                case "масло сливочное": return 180;
                case "сливки": return 500;
                case "яйца": return 500;
                case "мука": case "сахар": case "гречка": case "рис": case "макароны": case "овсяные хлопья": return 1000;
                case "масло подсолнечное": case "масло оливковое": return 1000;
                case "хлеб": return 400;
                case "куриное филе": case "говядина": case "свинина": case "фарш": case "рыба": return 1000;
                case "картофель": case "морковь": case "лук": case "капуста": case "свекла": case "тыква": return 1000;
                case "помидор": case "огурец": case "перец": case "грибы": return 1000;
                case "яблоко": case "банан": case "груша": case "апельсин": return 1000;
                case "томатная паста": return 500;
                case "соль": return 1000;
                default:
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