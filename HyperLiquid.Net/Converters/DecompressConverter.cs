using CryptoExchange.Net;
using HyperLiquid.Net.Objects.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace HyperLiquid.Net.Converters
{
    internal class DecompressConverter<T> : JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                return default!;

            var str = reader.GetString();
            var base64Decoded = Convert.FromBase64String(str!);
            var decompressed = base64Decoded.Decompress();
            var valueReader = new Utf8JsonReader(decompressed);
            var document = JsonDocument.ParseValue(ref valueReader);

            return document.Deserialize<T>((JsonTypeInfo<T>)options.GetTypeInfo(typeof(T)))!;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
