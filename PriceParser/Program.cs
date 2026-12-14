using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SQLite;
using MealPlanner.Core;

[Table("products")]
public class CachedProductRow
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Name { get; set; }
    public string Canonical { get; set; }
    public string Category { get; set; }
    public decimal Price { get; set; }
    public decimal PricePerKg { get; set; }
    public double WeightGrams { get; set; }
    public string Unit { get; set; }
    public DateTime UpdatedAt { get; set; }
}

class Program
{
    // === ТВОЯ НОВАЯ КУКА ===
    private const string Cookie = "hg-client-security=38UYsvefe3JOcN1sqyfCfnmAbIs; apiTokenS=c09itIqF1S4VhMgxWFeDhUquZwHRGIJF; _ym_uid=1768855833116140951; apiToken=c09itIqF1S4VhMgxWFeDhUquZwHRGIJF; needCookieUpdate=1; apiTokenHttpOnly=1; adult=false; discountCardNumber=undefined; E_UUID=d126f2fc-5e6d-474a-b46d-63699676b436; _userGUID=66277ea6-4c90-9f84-88b5-37f02540feaf; _gcl_au=1.1.700638257.1796045743; _ga=GA1.1.116453661.1796045743; _ym_d=1796045744; _tt_enable_cookie=1; _ttp=01M8PAP9N60REW03743WXPBJPH_.tt.1.1796045743782; onboarding=%7B%22buttonsUnderSearch%22%3Atrue%7D; firstLoad=true; _ym_isad=2; mdd=0; profile=%7B%22isAdult%22%3Afalse%2C%22dateRegistration%22%3Anull%2C%22inFavorite%22%3A0%2C%22ordersCount%22%3A0%2C%22ordersActiveCount%22%3A0%2C%22isPaymentRequired%22%3Afalse%2C%22feedbackRequestsCount%22%3A0%2C%22certificatesCount%22%3A0%2C%22latestOrderId%22%3Anull%2C%22needPacket%22%3A%22undefined%22%2C%22packetsUrl%22%3A%22https%3A%2F%2Fedostavka.by%2Fnews%2F281%22%2C%22geocoderUrl%22%3A%22https%3A%2F%2Fgeo.edostavka.by%3Fweb_direction_id%3D64%26user_id%3D59076600%22%2C%22personalInfo%22%3Anull%2C%22currentRecipient%22%3A%7B%22isCurrent%22%3Atrue%2C%22city%22%3A%22%D0%9C%D0%B8%D0%BD%D1%81%D0%BA%22%2C%22id%22%3A826894%2C%22phone%22%3A%22375292515387%22%2C%22email%22%3A%22%22%2C%22surname%22%3A%22%D0%AE%D1%80%D1%87%D0%B5%D0%BD%D0%BA%D0%BE%22%2C%22name%22%3A%22%D0%90%D0%BB%D0%B5%D0%BA%D1%81%D0%B5%D0%B9%22%2C%22patronymic%22%3A%22%22%2C%22remoteAddressId%22%3A9359322%2C%22addressFullName%22%3A%22%D0%B3.%20%D0%9C%D0%B8%D0%BD%D1%81%D0%BA%2C%20%D0%BF%D1%80.%20%D0%96%D1%83%D0%BA%D0%BE%D0%B2%D0%B0%2C%2029%22%2C%22addressShortName%22%3A%22%D0%BF%D1%80.%20%D0%96%D1%83%D0%BA%D0%BE%D0%B2%D0%B0%2C%2029%22%2C%22districtName%22%3A%22%D0%9C%D0%B8%D0%BD%D1%81%D0%BA%22%2C%22comment%22%3A%22%22%2C%22longitude%22%3A27.5048041%2C%22latitude%22%3A53.8849543%2C%22porch%22%3A%22%22%2C%22floor%22%3A%2212%22%2C%22flat%22%3A%2223%22%2C%22isServiced%22%3Atrue%2C%22isPrivateHouse%22%3Afalse%2C%22location%22%3Anull%7D%2C%22nearestSlots%22%3A%5B%7B%22id%22%3A6558002%2C%22type%22%3A1%2C%22date%22%3A1797195600%2C%22timeStart%22%3A1797276600%2C%22timeStop%22%3A1797279000%2C%22formattedString%22%3A%2222%3A30%20-%2023%3A10%22%2C%22minOrderAmount%22%3A0%2C%22deliveryType%22%3A%22express%22%7D%2C%7B%22id%22%3A6558742%2C%22type%22%3A0%2C%22date%22%3A1797282000%2C%22timeStart%22%3A1797303600%2C%22timeStop%22%3A1797307200%2C%22formattedString%22%3A%2206%3A00%20-%2007%3A00%22%2C%22minOrderAmount%22%3A69%2C%22deliveryType%22%3A%22default%22%7D%5D%2C%22earliestDelivery%22%3A%7B%22formattedString%22%3A%2206%3A00%20-%2007%3A00%22%2C%22deliveryDate%22%3A1797282000%2C%22deliveryTimeStart%22%3A1797303600%2C%22deliveryTimeStop%22%3A1797307200%2C%22minBasketAmount%22%3A69%2C%22deliveryPrice%22%3A0%7D%2C%22earliestDeliveryExpress%22%3A%7B%22formattedString%22%3A%2222%3A30%20-%2023%3A10%22%2C%22deliveryDate%22%3A1797195600%2C%22deliveryTimeStart%22%3A1797276600%2C%22deliveryTimeStop%22%3A1797279000%2C%22minBasketAmount%22%3A0%2C%22deliveryPrice%22%3A11.99%7D%2C%22acceptedTargets%22%3A%5B%5D%2C%22discountCard%22%3Anull%2C%22warehouseMode%22%3A%22off%22%7D; EventNumber=6; _ga_Z4H1DLFFFT=GS2.1.s1797254826$o7$g1$t1797254978$j47$l0$h1872547248; ttcsid=1797254826523::LnZr6-revvCf-m9QPxec.7.1797254979268.0::1.149376.152526::144367.8.555.210::89785.37.0; ttcsid_CDMFH6RC77U15JGRK2TG=1797254826522::ACrOMxQCs4yozxZQ7EXv.7.1797254979269.1";

    private static readonly HttpClient Http = new HttpClient();

    // === КАТЕГОРИИ (ID из файла 4.txt) ===
    private static readonly Dictionary<string, string> Categories = new Dictionary<string, string>
    {
        { "maslo", "5042" },             // Масло сливочное
        { "moloko", "5198" },            // Молоко, сливки
        { "kefir", "5094" },             // Кефир
        { "tvorog", "5102" },            // Творог
        { "smetana", "5103" },           // Сметана
        { "syry", "5023" },              // Сыры
        { "yayca", "5145" },             // Яйца
        { "myaso", "5131" },             // Мясо
        { "ptica", "5297" },             // Птица
        { "ryba", "5185" },              // Рыба
        { "ovoshi", "5062" },            // Овощи
        { "frukty", "5292" },            // Фрукты
        { "bakaleya", "5034" },          // Бакалея
        { "hleb", "5329" },              // Хлеб
        { "napitki", "5309" },           // Вода, напитки
        { "zamorozka", "5258" },         // Заморозка
        { "sladosti", "5160" },          // Сладости
        { "orehi", "4976" },             // Орехи
        { "chay_kofe", "5150" },         // Чай, кофе
        { "sousy", "5256" },             // Соусы
        { "konservy", "5650" },          // Консервы
        { "kolbasy", "5645" },           // Колбасы
        { "krupy", "5271" },             // Крупы
        { "makarony", "4984" },          // Макароны
        { "muka", "5261" },              // Мука
        { "sahar", "5632" },             // Сахар
        { "sol", "5605" },               // Соль
        { "specii", "5621" },            // Специи
        { "maslo_rast", "5203" },        // Масло растительное
        { "griby", "5107" }              // Грибы
    };

    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Парсер Едоставка (Финальная версия) ===");

        string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "prices.db");
        if (File.Exists(dbPath)) File.Delete(dbPath);

        var db = new SQLiteConnection(dbPath);
        db.CreateTable<CachedProductRow>();

        int totalAdded = 0;

        foreach (var cat in Categories)
        {
            Console.WriteLine($"\nЗагрузка: {cat.Key} (ID: {cat.Value})...");
            try
            {
                var products = await FetchCategory(cat.Value, cat.Key);
                if (products.Count > 0)
                {
                    db.InsertAll(products);
                    totalAdded += products.Count;
                    Console.WriteLine($"  -> Добавлено {products.Count} товаров.");
                }
                else
                {
                    Console.WriteLine("  -> Товары не найдены.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  -> Ошибка: {ex.Message}");
            }

            await Task.Delay(1500); // Пауза
        }

        Console.WriteLine($"\nГотово! Всего в базе: {totalAdded} товаров.");
        Console.ReadKey();
    }

    static async Task<List<CachedProductRow>> FetchCategory(string categoryId, string categoryKey)
    {
        var result = new List<CachedProductRow>();

        // ПРАВИЛЬНЫЙ URL: edostavka.by (без дефиса)
        string url = $"https://edostavka.by/category/{categoryId}";

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/158.0.0.0 Safari/537.36 Edg/158.0.0.0");
        request.Headers.Add("Cookie", Cookie);

        var response = await Http.SendAsync(request);
        if (!response.IsSuccessStatusCode) return result;

        string html = await response.Content.ReadAsStringAsync();

        // Поиск JSON в __NEXT_DATA__
        var match = Regex.Match(html, @"<script id=""__NEXT_DATA__"" type=""application/json"">(.*?)</script>", RegexOptions.Singleline);
        if (!match.Success) return result;

        try
        {
            var root = JObject.Parse(match.Groups[1].Value);

            // Путь из файла (5).txt: props -> pageProps -> listing -> products
            var products = root["props"]?["pageProps"]?["listing"]?["products"] as JArray;

            if (products != null)
            {
                foreach (var p in products)
                {
                    string name = p["productName"]?.ToString();
                    if (string.IsNullOrEmpty(name)) continue;

                    // Цена
                    var priceObj = p["price"];
                    decimal price = (decimal)(priceObj?["discountedPrice"] ?? priceObj?["basePrice"] ?? 0);
                    if (price <= 0) continue;

                    // Вес из previewProperties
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

                    // Если вес не найден, пробуем угадать или ставим 1000
                    if (weight <= 0) weight = 1000;

                    decimal perKg = Math.Round(price / (decimal)(weight / 1000.0), 2);

                    result.Add(new CachedProductRow
                    {
                        Name = name.Replace("\u00ad", ""),
                        Canonical = IngredientNormalizer.Normalize(name),
                        Category = categoryKey,
                        Price = price,
                        PricePerKg = perKg,
                        WeightGrams = weight,
                        Unit = "г",
                        UpdatedAt = DateTime.Now
                    });
                }
            }
        }
        catch { }

        return result;
    }
}