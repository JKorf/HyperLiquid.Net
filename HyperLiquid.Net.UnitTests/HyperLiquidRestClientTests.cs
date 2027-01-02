using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.SystemTextJson;
using CryptoExchange.Net.Interfaces.Clients;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Testing;
using HyperLiquid.Net.Clients;
using HyperLiquid.Net.Objects;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Signer;
using Nethereum.Signer.Crypto;
using NUnit.Framework;
using System.Collections.Generic;
using System.Net.Http;
using CryptoExchange.Net.Web3;
using CryptoExchange.Net.SharedApis;
using HyperLiquid.Net.Objects.Options;
using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HyperLiquid.Net.UnitTests
{
    [TestFixture()]
    public class HyperLiquidRestClientTests
    {
        [Test]
        public void CheckNonDeterministSignatureExample1()
        {
            const string hash = "FACE28327892D757909E0DB4B499EC67D51AD9127BFBC53B96CCB173155D7B94";
            const string secret = "0x00000000000000000000000000000000000000000000000000000000000000bb";
            var authProvider = new HyperLiquidAuthenticationProvider(new HyperLiquidCredentials(new HyperLiquidCredential(EthKey.FromPrivateKey(secret))));
            var client = (RestApiClient)new HyperLiquidRestClient().SpotApi;

            CryptoExchange.Net.Testing.TestHelpers.CheckSignature(
                client,
                authProvider,
                HttpMethod.Post,
                "/exchange",
                (uriParams, bodyParams, headers) =>
                {
                    var signature = (Dictionary<string, object>)bodyParams["signature"];
                    var privateKey = new ECKey(secret.HexToByteArray(), true);
                    var r = signature["r"].ToString();
                    var s = signature["s"].ToString();
                    if (!r.StartsWith("0x"))
                    {
                        return $"bad start for r :{r}";
                    }
                    if (!s.StartsWith("0x"))
                    {
                        return $"bad start for s :{s}";
                    }
                    if (!int.TryParse(signature["v"].ToString(), out var v))
                    {
                        return $"v is not an int : {signature["v"]}";
                    }
                    ECDSASignature eCDSASignature = new ECDSASignature(
                            new Org.BouncyCastle.Math.BigInteger(r.Substring(2), 16),
                            new Org.BouncyCastle.Math.BigInteger(s.Substring(2), 16)
                            );
                    var binaryHash = hash.HexToByteArray();
                    var verifyResult = privateKey.Verify(binaryHash, eCDSASignature);
                    if (!verifyResult)
                    {
                        return "Bad Signature";
                    }
                    var recId = ECKey.RecoverFromSignature(eCDSASignature, binaryHash, true, privateKey.GetPubKey(false));
                    if (recId + 27 != v)
                    {
                        return $"Bad v. Expecting {recId + 27}, got {v}";
                    }
                    return "Good";
                },
                "Good",
                new Parameters(HyperLiquidExchange._parameterSerializationSettings)
                {
                    { "action", new Parameters(HyperLiquidExchange._parameterSerializationSettings)
                        {
                            { "type", "order" },
                            { "orders", new [] {
                                new Dictionary<string, object>{
                                    { "symbol", 105 },
                                    { "a", "123" }
                                }

                            } }
                        }
                    },
                },
                DateTimeConverter.ParseFromDouble(1499827320559),
                false);
        }

        [Test]
        public void CheckInterfaces()
        {
            CryptoExchange.Net.Testing.TestHelpers.CheckForMissingRestInterfaces<HyperLiquidRestClient>(
                ["IHyperLiquidRestClientAccount", "IHyperLiquidRestClientExchangeData", "IHyperLiquidRestClientTrading"]);
            // TODO marks intentionally missing interface, need to be able to specify exceptions
            //CryptoExchange.Net.Testing.TestHelpers.CheckForMissingSocketInterfaces<HyperLiquidSocketClient>(
            //    ["IHyperLiquidSocketClientApiAccount", "IHyperLiquidSocketClientApiExchangeData", "IHyperLiquidSocketClientApiTrading"]);
        }
		
        [Test]
        public void TestFuturesRestSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new HyperLiquidRestClient().FuturesApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestFuturesSocketSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new HyperLiquidSocketClient().FuturesApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestSpotRestSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new HyperLiquidRestClient().SpotApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestSpotSocketSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new HyperLiquidSocketClient().SpotApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestSpotRestSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new HyperLiquidRestClient().SpotApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public void TestSpotSocketSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new HyperLiquidSocketClient().SpotApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public void TestFuturesRestSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new HyperLiquidRestClient().FuturesApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public void TestFuturesSocketSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new HyperLiquidSocketClient().FuturesApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public async Task CancelAfterSucceedsOnDefaultOkResponse()
        {
            // scheduleCancel responds with the default action response, not with order data
            var client = CreateClientWithResponse("{\"status\":\"ok\",\"response\":{\"type\":\"default\"}}");

            var result = await client.FuturesApi.Trading.CancelAfterAsync(TimeSpan.FromSeconds(30));

            Assert.That(result.Success, Is.True, result.Error?.ToString());
        }
        [TestCase(DataDirection.Ascending, 1000L)]
        [TestCase(DataDirection.Descending, 3000L)]
        public async Task GetClosedFuturesOrdersAppliesLimitAfterSortingByDirection(DataDirection direction, long expectedTimestamp)
        {
            // historicalOrders returns the newest order first
            var client = CreateClientWithResponse(_historicalOrdersResponse);
            var symbol = new SharedSymbol(TradingMode.PerpetualLinear, "ETH", "USDC");

            var result = await client.FuturesApi.SharedApi.GetClosedFuturesOrdersAsync(new GetClosedOrdersRequest(symbol, limit: 1, direction: direction), null, default);

            Assert.That(result.Success, Is.True, result.Error?.ToString());
            Assert.That(result.Data.Select(x => x.UpdateTime), Is.EqualTo(new DateTime?[] { DateTimeConverter.ParseFromDouble(expectedTimestamp) }));
        }

        [TestCase(Enums.OrderType.StopMarket, true)]
        [TestCase(Enums.OrderType.TakeProfitMarket, true)]
        [TestCase(Enums.OrderType.StopLimit, false)]
        [TestCase(Enums.OrderType.TakeProfit, false)]
        public async Task PlaceTriggerOrderSendsIsMarketForMarketTriggerTypes(Enums.OrderType orderType, bool expectedIsMarket)
        {
            var handler = new RecordingHandler();
            var client = CreateClientWithHandler(handler);

            await client.FuturesApi.Trading.PlaceOrderAsync("ETH", Enums.OrderSide.Sell, orderType, 1, 3000, triggerPrice: 3000, tpSlType: Enums.TpSlType.TakeProfit);

            Assert.That(handler.RequestBodies.Single(), Does.Contain($"\"isMarket\":{(expectedIsMarket ? "true" : "false")}"));
        }

        [TestCase(Enums.OrderType.StopMarket, true)]
        [TestCase(Enums.OrderType.TakeProfitMarket, true)]
        [TestCase(Enums.OrderType.StopLimit, false)]
        [TestCase(Enums.OrderType.TakeProfit, false)]
        public async Task EditTriggerOrderSendsIsMarketForMarketTriggerTypes(Enums.OrderType orderType, bool expectedIsMarket)
        {
            var handler = new RecordingHandler();
            var client = CreateClientWithHandler(handler);

            await client.FuturesApi.Trading.EditOrderAsync("ETH", 1, null, Enums.OrderSide.Sell, orderType, 1, 3000, triggerPrice: 3000, tpSlType: Enums.TpSlType.TakeProfit);

            Assert.That(handler.RequestBodies.Single(), Does.Contain($"\"isMarket\":{(expectedIsMarket ? "true" : "false")}"));
        }

        [TestCase(1.5, "1500000")]
        [TestCase(-2, "-2000000")]
        public async Task UpdateIsolatedMarginSendsNtliAsUsdIntegerWithSixDecimals(decimal updateValue, string expectedNtli)
        {
            var handler = new RecordingHandler();
            var client = CreateClientWithHandler(handler);

            await client.FuturesApi.Trading.UpdateIsolatedMarginAsync("ETH", updateValue);

            Assert.That(handler.RequestBodies.Single(), Does.Contain($"\"ntli\":{expectedNtli}"));
        }

        private const string _historicalOrdersResponse = """
            [
                { "order": { "coin": "ETH", "side": "B", "limitPx": "3000", "sz": "0", "oid": 3, "timestamp": 3000, "triggerCondition": "N/A", "isTrigger": false, "triggerPx": "0.0", "children": [], "isPositionTpsl": false, "reduceOnly": false, "orderType": "Limit", "origSz": "1", "tif": "Gtc", "cloid": null }, "status": "filled", "statusTimestamp": 3000 },
                { "order": { "coin": "ETH", "side": "B", "limitPx": "3000", "sz": "0", "oid": 2, "timestamp": 2000, "triggerCondition": "N/A", "isTrigger": false, "triggerPx": "0.0", "children": [], "isPositionTpsl": false, "reduceOnly": false, "orderType": "Limit", "origSz": "1", "tif": "Gtc", "cloid": null }, "status": "filled", "statusTimestamp": 2000 },
                { "order": { "coin": "ETH", "side": "B", "limitPx": "3000", "sz": "0", "oid": 1, "timestamp": 1000, "triggerCondition": "N/A", "isTrigger": false, "triggerPx": "0.0", "children": [], "isPositionTpsl": false, "reduceOnly": false, "orderType": "Limit", "origSz": "1", "tif": "Gtc", "cloid": null }, "status": "filled", "statusTimestamp": 1000 }
            ]
            """;

        private static HyperLiquidRestClient CreateClientWithResponse(string response)
        {
            return new HyperLiquidRestClient(new HttpClient(new StaticResponseHandler(response)), null, Options.Create(new HyperLiquidRestOptions
            {
                AutoTimestamp = false,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz"),
                ApiCredentials = new HyperLiquidCredentials(new HyperLiquidCredential(EthKey.FromPrivateKey("0x0000000000000000000000000000000000000000000000000000000000000001")))
            }));
        }

        private static HyperLiquidRestClient CreateClientWithHandler(HttpMessageHandler handler)
        {
            return new HyperLiquidRestClient(new HttpClient(handler), null, Options.Create(new HyperLiquidRestOptions
            {
                AutoTimestamp = false,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz"),
                ApiCredentials = new HyperLiquidCredentials(new HyperLiquidCredential(EthKey.FromPrivateKey("0x0000000000000000000000000000000000000000000000000000000000000001")))
            }));
        }

        private class RecordingHandler : HttpMessageHandler
        {
            public List<string> RequestBodies { get; } = new List<string>();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                RequestBodies.Add(request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"status\":\"ok\",\"response\":{\"type\":\"order\",\"data\":{\"statuses\":[{\"resting\":{\"oid\":1}}]}}}", Encoding.UTF8, "application/json") };
            }
        }

        private class StaticResponseHandler(string response) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response, Encoding.UTF8, "application/json") });
        }
    }
}
