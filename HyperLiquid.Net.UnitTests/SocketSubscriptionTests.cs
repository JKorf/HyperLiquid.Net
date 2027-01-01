using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.SharedApis;
using CryptoExchange.Net.Testing;
using CryptoExchange.Net.Web3;
using HyperLiquid.Net.Clients;
using HyperLiquid.Net.Objects;
using HyperLiquid.Net.Objects.Models;
using HyperLiquid.Net.Objects.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HyperLiquid.Net.UnitTests
{
    [TestFixture]
    public class SocketSubscriptionTests
    {
        [Test]
        public async Task ValidateConcurrentSpotSubscriptions()
        {
            var logger = new LoggerFactory();
            logger.AddProvider(new TraceLoggerProvider());

            var client = new HyperLiquidSocketClient(Options.Create(new HyperLiquidSocketOptions
            {
                OutputOriginalData = true,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz")
            }), logger);

            var tester = new SocketSubscriptionValidator<HyperLiquidSocketClient>(client, "Subscriptions", "wss://api.hyperliquid.xyz/ws", "data");
            await tester.ValidateConcurrentAsync<HyperLiquidKline>(
                (client, handler) => client.SpotApi.ExchangeData.SubscribeToKlineUpdatesAsync("HYPE", Enums.KlineInterval.OneDay, handler),
                (client, handler) => client.SpotApi.ExchangeData.SubscribeToKlineUpdatesAsync("HYPE", Enums.KlineInterval.OneHour, handler),
                "Concurrent");
        }

        [Test]
        public async Task ValidateSpotSubscriptions()
        {
            var loggerFactory = new LoggerFactory();
            loggerFactory.AddProvider(new TraceLoggerProvider());
            var client = new HyperLiquidSocketClient(Options.Create(new HyperLiquidSocketOptions
            {
                OutputOriginalData = true,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz"),
                ApiCredentials = new HyperLiquidCredentials(new HyperLiquidCredential(EthKey.FromPrivateKey("0x0000000000000000000000000000000000000000000000000000000000000001")))
            }), loggerFactory);
            var tester = new SocketSubscriptionValidator<HyperLiquidSocketClient>(client, "Subscriptions", "wss://api.hyperliquid.xyz", "data");
            await tester.ValidateAsync<HyperLiquidTrade[]>((client, handler) => client.SpotApi.ExchangeData.SubscribeToTradeUpdatesAsync("HYPE", handler), "Trades");
            await tester.ValidateAsync<HyperLiquidBookTicker>((client, handler) => client.SpotApi.ExchangeData.SubscribeToBookTickerUpdatesAsync("HYPE", handler), "BookTicker", ignoreProperties: ["coin"]);
            await tester.ValidateAsync<Dictionary<string, decimal>>((client, handler) => client.SpotApi.ExchangeData.SubscribeToPriceUpdatesAsync(handler), "Prices", nestedJsonProperty: "data.mids");
            await tester.ValidateAsync<HyperLiquidKline>((client, handler) => client.SpotApi.ExchangeData.SubscribeToKlineUpdatesAsync("HYPE", Enums.KlineInterval.OneDay, handler), "Klines");
            await tester.ValidateAsync<HyperLiquidOrderBook>((client, handler) => client.SpotApi.ExchangeData.SubscribeToOrderBookUpdatesAsync("HYPE", handler), "OrderBook");
            await tester.ValidateAsync<HyperLiquidOrderBook>((client, handler) => client.SpotApi.ExchangeData.SubscribeToOrderBookUpdatesAsync("HYPE", handler, fast: false), "OrderBook");
            await tester.ValidateAsync<HyperLiquidOrderBook>((client, handler) => client.SpotApi.ExchangeData.SubscribeToOrderBookUpdatesAsync("HYPE", handler, fast: true), "OrderBookFast");
            await tester.ValidateAsync<HyperLiquidOrderStatus[]>((client, handler) => client.SpotApi.Trading.SubscribeToOrderUpdatesAsync(null, handler), "Order");
            await tester.ValidateAsync<HyperLiquidUserTrade[]>((client, handler) => client.SpotApi.Account.SubscribeToUserEventUpdatesAsync(null, handler), "UserEventTrade", nestedJsonProperty: "data.fills");
        }
        [Test]
        public async Task ValidateSharedFuturesOrderUpdatesMapTriggerOrderTypes()
        {
            var client = new HyperLiquidSocketClient(Options.Create(new HyperLiquidSocketOptions
            {
                OutputOriginalData = true,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz"),
                ApiCredentials = new HyperLiquidCredentials(new HyperLiquidCredential(EthKey.FromPrivateKey("0x0000000000000000000000000000000000000000000000000000000000000001")))
            }), new LoggerFactory());
            var tester = new SocketSubscriptionValidator<HyperLiquidSocketClient>(client, "Subscriptions", "wss://api.hyperliquid.xyz", "data");

            SharedFuturesOrderUpdate[]? received = null;
            await tester.ValidateAsync<SharedFuturesOrderUpdate[]>(
                (client, handler) => client.FuturesApi.SharedApi.SubscribeToFuturesOrderUpdatesAsync(new SubscribeFuturesOrderRequest(), update =>
                {
                    received = update.Data;
                    handler(update);
                }, default),
                "SharedFuturesTriggerOrder",
                skipUpdateValidation: true);

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.Single().OrderType, Is.EqualTo(SharedOrderType.Market));
        }

        [Test]
        public async Task ValidateSharedFuturesTickerUpdatesWithoutPreviousDayPrice()
        {
            var client = new HyperLiquidSocketClient(Options.Create(new HyperLiquidSocketOptions
            {
                OutputOriginalData = true,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz")
            }), new LoggerFactory());
            var tester = new SocketSubscriptionValidator<HyperLiquidSocketClient>(client, "Subscriptions", "wss://api.hyperliquid.xyz", "data");

            SharedTicker? received = null;
            await tester.ValidateAsync<SharedTicker>(
                (client, handler) => client.FuturesApi.SharedApi.SubscribeToTickerUpdatesAsync(new SubscribeTickerRequest(new SharedSymbol(TradingMode.PerpetualLinear, "ETH", "USDC")), update =>
                {
                    received = update.Data;
                    handler(update);
                }, default),
                "SharedFuturesTickerNoPreviousDayPrice",
                skipUpdateValidation: true);

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.LastPrice, Is.EqualTo(3000.5m));
            Assert.That(received.ChangePercentage, Is.Null);
        }

        [Test]
        public async Task ValidateSharedSpotTickerUpdatesWithoutPreviousDayPrice()
        {
            var client = new HyperLiquidSocketClient(Options.Create(new HyperLiquidSocketOptions
            {
                OutputOriginalData = true,
                Environment = HyperLiquidEnvironment.CreateCustom("UnitTest", "https://api.hyperliquid.xyz", "wss://api.hyperliquid.xyz")
            }), new LoggerFactory());
            var tester = new SocketSubscriptionValidator<HyperLiquidSocketClient>(client, "Subscriptions", "wss://api.hyperliquid.xyz", "data");

            SharedTicker? received = null;
            await tester.ValidateAsync<SharedTicker>(
                (client, handler) => client.SpotApi.SharedApi.SubscribeToTickerUpdatesAsync(new SubscribeTickerRequest(new SharedSymbol(TradingMode.Spot, "HYPE", "USDC")), update =>
                {
                    received = update.Data;
                    handler(update);
                }, default),
                "SharedSpotTickerNoPreviousDayPrice",
                skipUpdateValidation: true);

            Assert.That(received, Is.Not.Null);
            Assert.That(received!.LastPrice, Is.EqualTo(25.5m));
            Assert.That(received.ChangePercentage, Is.Null);
        }
    }
}
