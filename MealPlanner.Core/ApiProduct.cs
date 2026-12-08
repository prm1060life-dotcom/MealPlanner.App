using System.Collections.Generic;
using Newtonsoft.Json;

namespace MealPlanner.Core
{
    public class ApiPrice
    {
        [JsonProperty("basePrice")]
        public decimal BasePrice { get; set; }

        [JsonProperty("discountedPrice")]
        public decimal DiscountedPrice { get; set; }

        [JsonProperty("discountPercent")]
        public int? DiscountPercent { get; set; }

        [JsonProperty("measurePrice")]
        public string MeasurePrice { get; set; }

        [JsonProperty("isRedPrice")]
        public bool IsRedPrice { get; set; }
    }

    public class ApiQuantityInfo
    {
        [JsonProperty("measure")]
        public string Measure { get; set; }
    }

    public class ApiLegalInfo
    {
        [JsonProperty("trademarkName")]
        public string TrademarkName { get; set; }

        [JsonProperty("countryOfManufacture")]
        public string Country { get; set; }
    }

    public class ApiRestInfo
    {
        [JsonProperty("isAvailable")]
        public bool IsAvailable { get; set; }

        [JsonProperty("deliveryCountMax")]
        public int DeliveryCountMax { get; set; }
    }

    public class ApiProperty
    {
        [JsonProperty("propertyName")]
        public string PropertyName { get; set; }

        [JsonProperty("propertyValue")]
        public List<string> PropertyValue { get; set; }
    }

    // Готовые метки Е-доставки: "Халяль", "Без лактозы", "-11%"
    public class ApiIcon
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }
    }

    public class ApiRating
    {
        [JsonProperty("productRating")]
        public double? Rating { get; set; }

        [JsonProperty("productRatingCount")]
        public int RatingCount { get; set; }
    }

    public class ApiProduct
    {
        [JsonProperty("productId")]
        public int ProductId { get; set; }

        [JsonProperty("productName")]
        public string ProductName { get; set; }

        [JsonProperty("price")]
        public ApiPrice Price { get; set; }

        [JsonProperty("quantityInfo")]
        public ApiQuantityInfo QuantityInfo { get; set; }

        [JsonProperty("legalInfo")]
        public ApiLegalInfo LegalInfo { get; set; }

        [JsonProperty("restInformation")]
        public ApiRestInfo RestInformation { get; set; }

        [JsonProperty("images")]
        public List<string> Images { get; set; }

        [JsonProperty("previewProperties")]
        public List<ApiProperty> PreviewProperties { get; set; }

        [JsonProperty("icons")]
        public List<ApiIcon> Icons { get; set; }

        [JsonProperty("productRating")]
        public ApiRating ProductRating { get; set; }

        [JsonProperty("soldByWeight")]
        public bool SoldByWeight { get; set; }

        [JsonProperty("boughtCount")]
        public int BoughtCount { get; set; }
    }

    public class ListingData
    {
        [JsonProperty("products")]
        public List<ApiProduct> Products { get; set; }

        [JsonProperty("productsAmount")]
        public int ProductsAmount { get; set; }

        [JsonProperty("pageAmount")]
        public int PageAmount { get; set; }

        [JsonProperty("pageNumber")]
        public int PageNumber { get; set; }
    }

    public class ListingResponse
    {
        [JsonProperty("listing")]
        public ListingData Listing { get; set; }
    }
}