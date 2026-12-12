using HyperLiquid.Net.Objects.Models;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace HyperLiquid.Net.Converters
{
    internal class AccountLedgerConverter : JsonConverter<HyperLiquidAccountLedger>
    {
        public override HyperLiquidAccountLedger? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var result = new HyperLiquidAccountLedger();
            var deposits = new List<HyperLiquidUserLedger<HyperLiquidDeposit>>();
            var withdrawals = new List<HyperLiquidUserLedger<HyperLiquidWithdrawal>>();
            var transfers = new List<HyperLiquidUserLedger<HyperLiquidInternalTransfer>>();
            var liquidations = new List<HyperLiquidUserLedger<HyperLiquidLiquidation>>();
            var spotTransfers = new List<HyperLiquidUserLedger<HyperLiquidSpotTransfer>>();

            var document = JsonDocument.ParseValue(ref reader);
            foreach (var item in document.RootElement.EnumerateArray())
            {
                var type = item.GetProperty("delta").GetProperty("type").GetString();
                switch (type)
                {
                    case "deposit":
                        deposits.Add(item.Deserialize<HyperLiquidUserLedger<HyperLiquidDeposit>>((JsonTypeInfo<HyperLiquidUserLedger<HyperLiquidDeposit>>)options.GetTypeInfo(typeof(HyperLiquidUserLedger<HyperLiquidDeposit>)))!);
                        break;
                    case "withdraw":
                        withdrawals.Add(item.Deserialize<HyperLiquidUserLedger<HyperLiquidWithdrawal>>((JsonTypeInfo<HyperLiquidUserLedger<HyperLiquidWithdrawal>>)options.GetTypeInfo(typeof(HyperLiquidUserLedger<HyperLiquidWithdrawal>)))!);
                        break;
                    case "accountClassTransfer":
                        transfers.Add(item.Deserialize<HyperLiquidUserLedger<HyperLiquidInternalTransfer>>((JsonTypeInfo<HyperLiquidUserLedger<HyperLiquidInternalTransfer>>)options.GetTypeInfo(typeof(HyperLiquidUserLedger<HyperLiquidInternalTransfer>)))!);
                        break;
                    case "liquidation":
                        liquidations.Add(item.Deserialize<HyperLiquidUserLedger<HyperLiquidLiquidation>>((JsonTypeInfo<HyperLiquidUserLedger<HyperLiquidLiquidation>>)options.GetTypeInfo(typeof(HyperLiquidUserLedger<HyperLiquidLiquidation>)))!);
                        break;
                    case "spotTransfer":
                        spotTransfers.Add(item.Deserialize<HyperLiquidUserLedger<HyperLiquidSpotTransfer>>((JsonTypeInfo<HyperLiquidUserLedger<HyperLiquidSpotTransfer>>)options.GetTypeInfo(typeof(HyperLiquidUserLedger<HyperLiquidSpotTransfer>)))!);
                        break;
                }
            }

            result.Deposits = deposits.ToArray();
            result.Withdrawals = withdrawals.ToArray();
            result.InternalTransfer = transfers.ToArray();
            result.Liquidations = liquidations.ToArray();
            result.SpotTransfers = spotTransfers.ToArray();
            return result;
        }

        public override void Write(Utf8JsonWriter writer, HyperLiquidAccountLedger value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (var item in value.Withdrawals)
                WriteItem(writer, item, "withdraw", options);
            foreach (var item in value.Deposits)
                WriteItem(writer, item, "deposit", options);
            foreach (var item in value.Liquidations)
                WriteItem(writer, item, "liquidation", options);
            foreach (var item in value.SpotTransfers)
                WriteItem(writer, item, "spotTransfer", options);
            foreach (var item in value.InternalTransfer)
                WriteItem(writer, item, "accountClassTransfer", options);
            writer.WriteEndArray();
        }

        private static void WriteItem<T>(Utf8JsonWriter writer, HyperLiquidUserLedger<T> item, string type, JsonSerializerOptions options)
        {
            // Serialize the entry, then write it back with the delta type added so the result can be read again by this converter
            var element = JsonSerializer.SerializeToElement(item, (JsonTypeInfo<HyperLiquidUserLedger<T>>)options.GetTypeInfo(typeof(HyperLiquidUserLedger<T>)));
            writer.WriteStartObject();
            foreach (var property in element.EnumerateObject())
            {
                if (!property.NameEquals("delta"))
                {
                    property.WriteTo(writer);
                    continue;
                }

                writer.WritePropertyName(property.Name);
                writer.WriteStartObject();
                writer.WriteString("type", type);
                foreach (var deltaProperty in property.Value.EnumerateObject())
                    deltaProperty.WriteTo(writer);
                writer.WriteEndObject();
            }
            writer.WriteEndObject();
        }
    }
}
