using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MealPlanner.Core;
using Newtonsoft.Json;

namespace MealPlanner.Data
{
    public class ProductParser
    {
        public List<StoreProduct> ParseListing(string json, int categoryId)
        {
            var response = JsonConvert.DeserializeObject<ListingResponse>(json);
            if (response == null || response.Listing == null || response.Listing.Products == null)
                return new List<StoreProduct>();

            var result = new List<StoreProduct>();
            foreach (var p in response.Listing.Products)
            {
                if (p.RestInformation != null && !p.RestInformation.IsAvailable) continue;

                decimal price = p.Price != null ? p.Price.DiscountedPrice : 0;
                decimal? oldPrice = (p.Price != null && p.Price.BasePrice > price)
                    ? p.Price.BasePrice : (decimal?)null;

                // measurePrice из API — проверено, всегда цена за кг/л
                decimal measure = 0;
                if (p.Price != null && !string.IsNullOrEmpty(p.Price.MeasurePrice))
                    decimal.TryParse(p.Price.MeasurePrice.Replace(',', '.'),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out measure);

                var kind = IngredientNormalizer.DetectKind(p.ProductName);
                if (kind == ProductKind.Fresh)
                    kind = IngredientNormalizer.KindByCategory(categoryId);

                // Метки диет из icons (не скидки)
                var labels = new List<string>();
                if (p.Icons != null)
                    foreach (var ic in p.Icons)
                        if (ic != null && !string.IsNullOrEmpty(ic.Name) && !ic.Name.StartsWith("-"))
                            labels.Add(ic.Name);

                result.Add(new StoreProduct
                {
                    ExternalId = p.ProductId.ToString(),
                    Name = p.ProductName ?? "",
                    Brand = p.LegalInfo != null ? (p.LegalInfo.TrademarkName ?? "") : "",
                    Country = p.LegalInfo != null ? (p.LegalInfo.Country ?? "") : "",
                    Price = price,
                    OldPrice = oldPrice,
                    DiscountPercent = (p.Price != null && p.Price.DiscountPercent.HasValue)
                        ? p.Price.DiscountPercent.Value : 0,
                    ApiMeasurePrice = measure,
                    Unit = p.QuantityInfo != null ? p.QuantityInfo.Measure : "шт",
                    WeightOrVolume = ExtractVolume(p),
                    Url = "https://edostavka.by/product/" + p.ProductId,
                    ImageUrl = (p.Images != null && p.Images.Count > 0) ? p.Images[0] : "",
                    CategoryId = categoryId,
                    Kind = kind,
                    Labels = labels,
                    Rating = (p.ProductRating != null && p.ProductRating.Rating.HasValue)
                        ? p.ProductRating.Rating.Value : 0,
                    RatingCount = p.ProductRating != null ? p.ProductRating.RatingCount : 0,
                    AvailableCount = p.RestInformation != null ? p.RestInformation.DeliveryCountMax : 0,
                    Popularity = p.BoughtCount,
                    ParsedAt = DateTime.Now
                });
            }
            return result;
        }

        private double ExtractVolume(ApiProduct p)
        {
            if (p.PreviewProperties != null)
            {
                var prop = p.PreviewProperties.FirstOrDefault(x =>
                    x.PropertyName != null &&
                    (x.PropertyName.Contains("Объем") || x.PropertyName.Contains("Объём") ||
                     x.PropertyName.Contains("Масса") || x.PropertyName.Contains("Вес")));

                if (prop != null && prop.PropertyValue != null && prop.PropertyValue.Count > 0)
                {
                    double v;
                    if (double.TryParse(prop.PropertyValue[0].Replace(',', '.'),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out v))
                    {
                        // "Масса, г" → переводим в кг
                        if (prop.PropertyName.Contains("Масса") || prop.PropertyName.Contains("Вес"))
                        {
                            if (v > 20) v /= 1000.0;
                        }
                        return v;
                    }
                }
            }

            if (!string.IsNullOrEmpty(p.ProductName))
            {
                var m = Regex.Match(p.ProductName.ToLower(), @"(\d+[.,]?\d*)\s*(кг|г|л|мл)");
                if (m.Success)
                {
                    double v;
                    if (double.TryParse(m.Groups[1].Value.Replace(',', '.'),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out v))
                    {
                        string u = m.Groups[2].Value;
                        if (u == "г" || u == "мл") v /= 1000.0;
                        return v;
                    }
                }
            }
            return 0;
        }
    }
}