using CryptoExchange.Net;
using CryptoExchange.Net.Converters.SystemTextJson;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Sockets;
using HyperLiquid.Net.Enums;
using HyperLiquid.Net.Interfaces.Clients.BaseApi;
using HyperLiquid.Net.Objects.Internal;
using HyperLiquid.Net.Objects.Models;
using HyperLiquid.Net.Objects.Sockets;
using HyperLiquid.Net.Objects.Sockets.Subscriptions;
using HyperLiquid.Net.Utils;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HyperLiquid.Net.Clients.BaseApi
{
    internal partial class HyperLiquidSocketClientApiExchangeData : IHyperLiquidSocketClientApiExchangeData
    {
        protected readonly HyperLiquidSocketClientApi _baseClient;
        protected readonly ILogger _logger;

        #region constructor/destructor

        /// <summary>
        /// ctor
        /// </summary>
        internal HyperLiquidSocketClientApiExchangeData(ILogger logger, HyperLiquidSocketClientApi baseClient)
        {
            _logger = logger;
            _baseClient = baseClient;
        }
        #endregion

        #region Get Prices

        /// <inheritdoc />
        public async Task<QueryResult<Dictionary<string, decimal>>> GetPricesAsync(string? dex = null, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "allMids" }
            };
            parameters.Add("dex", dex);
            var result = await _baseClient.QueryInternalAsync(new HyperLiquidRequestQuery<Dictionary<string, decimal>>(_baseClient, "post", "info", parameters, false), ct).ConfigureAwait(false);
            if (!result.Success)
                return QueryResult.Fail<Dictionary<string, decimal>>(result);

            var resultMapped = new Dictionary<string, decimal>();
            foreach (var item in result.Data)
            {
                var nameRes = await HyperLiquidUtils.GetSymbolNameFromExchangeNameAsync(_baseClient.BaseClient, item.Key).ConfigureAwait(false);
                resultMapped.Add(nameRes.Data ?? item.Key, item.Value);
            }

            return QueryResult.Ok(result, resultMapped);
        }

        #endregion

        #region Get Order Book

        /// <inheritdoc />
        public async Task<QueryResult<HyperLiquidOrderBook>> GetOrderBookAsync(string symbol, int? numberSignificantFigures = null, int? mantissa = null, CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return QueryResult.Fail<HyperLiquidOrderBook>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "l2Book" },
                { "coin", coin }
            };

            parameters.Add("nSigFigs", numberSignificantFigures);
            parameters.Add("mantissa", mantissa);

            var result = await _baseClient.QueryInternalAsync(new HyperLiquidRequestQuery<HyperLiquidOrderBook>(_baseClient, "post", "info", parameters, false), ct).ConfigureAwait(false);
            return result;
        }

        #endregion

        #region Get Klines

        /// <inheritdoc />
        public async Task<QueryResult<HyperLiquidKline[]>> GetKlinesAsync(string symbol, KlineInterval interval, DateTime startTime, DateTime endTime, CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return QueryResult.Fail<HyperLiquidKline[]>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var innerParameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings);
            innerParameters.Add("coin", coin);
            innerParameters.Add("interval", interval);
            innerParameters.Add("startTime", startTime);
            innerParameters.Add("endTime", endTime);

            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "candleSnapshot" },
                { "req", innerParameters }
            };

            var result = await _baseClient.QueryInternalAsync(new HyperLiquidRequestQuery<HyperLiquidKline[]>(_baseClient, "post", "info", parameters, false), ct).ConfigureAwait(false);
            //if (result.ResponseStatusCode == (HttpStatusCode)500 && result.Error?.ErrorType == ErrorType.Unknown)
            //    return result.AsError<HyperLiquidKline[]>(new ServerError(new ErrorInfo(ErrorType.UnknownSymbol, "Symbol not found")));

            return result;
        }

        #endregion

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToPriceUpdatesAsync(Action<DataEvent<Dictionary<string, decimal>>> onMessage, CancellationToken ct = default)
            => SubscribeToPriceUpdatesAsync(null, onMessage, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToPriceUpdatesAsync(string? dex, Action<DataEvent<Dictionary<string, decimal>>> onMessage, CancellationToken ct = default)
        {
            var result = await HyperLiquidUtils.UpdateSpotSymbolInfoAsync(_baseClient.BaseClient).ConfigureAwait(false);
            if (!result.Success)
                return WebSocketResult.Fail<UpdateSubscription>(_baseClient.Exchange, result.Error!);

            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidMidsUpdate>>((receiveTime, originalData, invocations, data) =>
            {
                var mappingResult = HyperLiquidUtils.GetSymbolNameFromExchangeName(_baseClient.ClientOptions.Environment.Name, data.Data.Mids.Keys);
                var dictData = data.Data.Mids.ToDictionary(x =>
                {
                    if (HyperLiquidUtils.ExchangeSymbolIsSpotSymbol(x.Key))
                        return mappingResult.TryGetValue(x.Key, out var name) ? name : x.Key;

                    return x.Key;
                }, x => x.Value);

                onMessage(
                    new DataEvent<Dictionary<string, decimal>>(HyperLiquidExchange.ExchangeName, dictData, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithStreamId(data.Channel)
                    );
            });


            var subscription = new HyperLiquidSubscription<HyperLiquidMidsUpdate>(_logger, _baseClient, "allMids", null, new Dictionary<string, object>
            {
                { "dex", dex ?? "" }
            }, internalHandler, false);
            return await _baseClient.SubscribeInternalAsync(subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToKlineUpdatesAsync(string symbol, KlineInterval interval, Action<DataEvent<HyperLiquidKline>> onMessage, CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return WebSocketResult.Fail<UpdateSubscription>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidKline>>((receiveTime, originalData, invocation, data) =>
            {
                data.Data.Symbol = symbol;
                onMessage(
                    new DataEvent<HyperLiquidKline>(HyperLiquidExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(symbol)
                        .WithStreamId(data.Channel)
                    );
            });

            var intervalStr = EnumConverter.GetString(interval);
            var subscription = new HyperLiquidSubscription<HyperLiquidKline>(_logger, _baseClient, "candle", $"{coin}{interval}", new Dictionary<string, object>
            {
                { "coin", coin },
                { "interval", intervalStr }
            },
            internalHandler, false);
            return await _baseClient.SubscribeInternalAsync(subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(
            string symbol,
            Action<DataEvent<HyperLiquidOrderBook>> onMessage, 
            int? nSigFigs = null, 
            int? mantissa = null,
            bool? fast = null,
            CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return WebSocketResult.Fail<UpdateSubscription>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidOrderBook>>((receiveTime, originalData, invocation, data) =>
            {
                _baseClient.UpdateTimeOffset(data.Data.Timestamp);

                data.Data.Symbol = symbol;
                onMessage(
                    new DataEvent<HyperLiquidOrderBook>(HyperLiquidExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(symbol)
                        .WithStreamId(data.Channel)
                        .WithDataTimestamp(data.Data.Timestamp, _baseClient.GetTimeOffset())
                    );
            });

            var parameters = new Dictionary<string, object>
            {
                { "coin", coin }
            };
            
            parameters.AddOptionalParameter("nSigFigs", nSigFigs);
            parameters.AddOptionalParameter("mantissa", mantissa);
            parameters.AddOptionalParameter("fast", fast == true ? fast : null);

            var subscription = new HyperLiquidSubscription<HyperLiquidOrderBook>(_logger, _baseClient, "l2Book", coin, parameters, internalHandler, false);
            return await _baseClient.SubscribeInternalAsync(subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToIncrementalOrderBookUpdatesAsync(
            string symbol,
            Action<DataEvent<HyperLiquidOrderBookUpdate>> onMessage,
            int? nSigFigs = null,
            int? mantissa = null,
            CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return WebSocketResult.Fail<UpdateSubscription>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidOrderBookUpdate>>((receiveTime, originalData, invocation, data) =>
            {
                var time = data.Data.SnapshotUpdate?.Timestamp ?? data.Data.DeltaUpdate!.Timestamp;
                _baseClient.UpdateTimeOffset(time);

                if (data.Data.SnapshotUpdate != null)
                    data.Data.SnapshotUpdate.Symbol = symbol;
                else
                    data.Data.DeltaUpdate!.Symbol = symbol;
                onMessage(
                    new DataEvent<HyperLiquidOrderBookUpdate>(HyperLiquidExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithUpdateType(data.Data.SnapshotUpdate != null ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithSymbol(symbol)
                        .WithStreamId(data.Channel)
                        .WithDataTimestamp(time, _baseClient.GetTimeOffset())
                    );
            });

            var parameters = new Dictionary<string, object>
            {
                { "c", coin }
            };

            parameters.AddOptionalParameter("s", nSigFigs);
            parameters.AddOptionalParameter("m", mantissa);

            var subscription = new HyperLiquidSubscription<HyperLiquidOrderBookUpdate>(_logger, _baseClient, "l2", coin, parameters, internalHandler, false);
            return await _baseClient.SubscribeInternalAsync(subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(string symbol, Action<DataEvent<HyperLiquidTrade[]>> onMessage, CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return WebSocketResult.Fail<UpdateSubscription>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidTrade[]>>((receiveTime, originalData, invocation, data) =>
            {
                var timestamp = data.Data.Max(x => x.Timestamp);
                if (invocation != 1)
                    _baseClient.UpdateTimeOffset(timestamp);

                foreach (var trade in data.Data)
                    trade.Symbol = symbol;

                onMessage(
                    new DataEvent<HyperLiquidTrade[]>(HyperLiquidExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithUpdateType(invocation == 1 ? SocketUpdateType.Snapshot : SocketUpdateType.Update)
                        .WithSymbol(symbol)
                        .WithStreamId(data.Channel)
                        .WithDataTimestamp(timestamp, _baseClient.GetTimeOffset())
                    );
            });

            var subscription = new HyperLiquidSubscription<HyperLiquidTrade[]>(_logger, _baseClient, "trades", coin, new Dictionary<string, object>
            {
                { "coin", coin },
            },
            internalHandler, false);
            return await _baseClient.SubscribeInternalAsync( subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(string symbol, Action<DataEvent<HyperLiquidBookTicker>> onMessage, CancellationToken ct = default)
        {
            var coin = symbol;
            if (HyperLiquidUtils.SymbolIsExchangeSpotSymbol(coin))
            {
                // Spot symbol
                var spotName = await HyperLiquidUtils.GetExchangeNameFromSymbolNameAsync(_baseClient.BaseClient, symbol).ConfigureAwait(false);
                if (!spotName.Success)
                    return WebSocketResult.Fail<UpdateSubscription>(_baseClient.Exchange, spotName.Error);

                coin = spotName.Data;
            }

            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidBookTicker>>((receiveTime, originalData, invocation, data) =>
            {
                _baseClient.UpdateTimeOffset(data.Data.Timestamp);

                data.Data.Symbol = symbol;

                onMessage(
                    new DataEvent<HyperLiquidBookTicker>(HyperLiquidExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(symbol)
                        .WithStreamId(data.Channel)
                        .WithDataTimestamp(data.Data.Timestamp, _baseClient.GetTimeOffset())
                    );
            });

            var subscription = new HyperLiquidSubscription<HyperLiquidBookTicker>(_logger, _baseClient, "bbo", coin, new Dictionary<string, object>
            {
                { "coin", coin },
            },
            internalHandler, false);
            return await _baseClient.SubscribeInternalAsync(subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToAllDexTickerUpdatesAsync(Action<DataEvent<HyperLiquidFuturesAllDexesTickerUpdate>> onMessage, CancellationToken ct = default)
        {
            
            var internalHandler = new Action<DateTime, string?, int, HyperLiquidSocketUpdate<HyperLiquidFuturesAllDexesTickerUpdate>>((receiveTime, originalData, invocation, data) =>
            {
                onMessage(
                    new DataEvent<HyperLiquidFuturesAllDexesTickerUpdate>(HyperLiquidExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithStreamId(data.Channel)
                    );
            });

            var subscription = new HyperLiquidSubscription<HyperLiquidFuturesAllDexesTickerUpdate>(_logger, _baseClient, "allDexsAssetCtxs", null, new Dictionary<string, object>
            {
            },
            internalHandler, false);
            return await _baseClient.SubscribeInternalAsync(subscription, ct).ConfigureAwait(false);
        }
    }
}
