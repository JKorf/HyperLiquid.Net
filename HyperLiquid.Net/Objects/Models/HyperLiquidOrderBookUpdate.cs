using CryptoExchange.Net.Attributes;
using CryptoExchange.Net.Converters;
using CryptoExchange.Net.Converters.SystemTextJson;
using CryptoExchange.Net.Interfaces;
using HyperLiquid.Net.Converters;
using System;
using System.Text.Json.Serialization;

namespace HyperLiquid.Net.Objects.Models
{
    /// <summary>
    /// Order book
    /// </summary>
    [SerializationModel]
    public record HyperLiquidOrderBookUpdate
    {
        /// <summary>
        /// ["<c>s</c>"] Snapshot update
        /// </summary>
        [JsonPropertyName("s")]
        public HyperLiquidOrderBook? SnapshotUpdate { get; set; } = null;
        /// <summary>
        /// ["<c>u</c>"] Delta update
        /// </summary>
        [JsonPropertyName("u")]
        public HyperLiquidOrderBookDeltaUpdate? DeltaUpdate { get; set; } = null;
        [JsonInclude, JsonPropertyName("c")]
        [JsonConverter(typeof(DecompressConverter<HyperLiquidOrderBookDeltaUpdate>))]
        internal HyperLiquidOrderBookDeltaUpdate? DeltaUpdateInt { set => DeltaUpdate = value; }
    }

    /// <summary>
    /// Delta update
    /// </summary>
    public record HyperLiquidOrderBookDeltaUpdate
    {
        /// <summary>
        /// ["<c>c</c>"] Symbol 
        /// </summary>
        [JsonPropertyName("c")]
        public string Symbol { get; set; } = string.Empty;
        /// <summary>
        /// ["<c>t</c>"] Data timestamp
        /// </summary>
        [JsonPropertyName("t")]
        public DateTime Timestamp { get; set; }
        /// <summary>
        /// ["<c>l</c>"] Levels
        /// </summary>
        [JsonPropertyName("l")]
        public HyperLiquidOrderBookUpdateLevels Levels { get; set; } = null!;
        /// <summary>
        /// ["<c>r</c>"] Levels
        /// </summary>
        [JsonPropertyName("r")]
        public HyperLiquidOrderBookRemoveLevels RemoveLevels { get; set; } = null!;
    }

    /// <summary>
    /// Update levels
    /// </summary>
    [JsonConverter(typeof(ArrayConverter<HyperLiquidOrderBookUpdateLevels>))]
    public record HyperLiquidOrderBookUpdateLevels
    {
        /// <summary>
        /// Updated bids
        /// </summary>
        [ArrayProperty(0)]
        [JsonConversion]
        public HyperLiquidOrderBookUpdateLevel[] Bids { get; set; } = [];
        /// <summary>
        /// Updated asks
        /// </summary>
        [ArrayProperty(1)]
        [JsonConversion]
        public HyperLiquidOrderBookUpdateLevel[] Asks { get; set; } = [];

    }

    /// <summary>
    /// Update level
    /// </summary>
    public record HyperLiquidOrderBookUpdateLevel : ISymbolOrderBookEntry
    {
        /// <summary>
        /// Price
        /// </summary>
        [JsonPropertyName("p")]
        public decimal Price { get; set; }
        /// <summary>
        /// Quantity
        /// </summary>
        [JsonPropertyName("s")]
        public decimal Quantity { get; set; }
    }

    /// <summary>
    /// Order book levels
    /// </summary>
    [JsonConverter(typeof(ArrayConverter<HyperLiquidOrderBookRemoveLevels>))]
    [SerializationModel]
    public record HyperLiquidOrderBookRemoveLevels
    {
        /// <summary>
        /// Bids
        /// </summary>
        [ArrayProperty(0), JsonConversion]
        public decimal[] Bids { get; set; } = [];
        /// <summary>
        /// Asks
        /// </summary>
        [ArrayProperty(1), JsonConversion]
        public decimal[] Asks { get; set; } = [];
    }
}
