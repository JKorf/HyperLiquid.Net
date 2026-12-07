using CryptoExchange.Net;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using HyperLiquid.Net.Interfaces.Clients.FuturesApi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HyperLiquid.Net.Clients.FuturesApi
{
    internal partial class HyperLiquidSocketClientFuturesSharedApi
    {
        #region Subscribe Order Book

        public SubscribeOrderBookOptions SubscribeOrderBookOptions { get; } = new SubscribeOrderBookOptions(_exchangeName, false, new[] { 5, 20 }, false);
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(SubscribeOrderBookRequest request, Action<DataEvent<SharedOrderBook>> handler, CancellationToken ct)
        {
            var validationError = SubscribeOrderBookOptions.ValidateRequest(request, this);
            if (validationError != null)
                return WebSocketResult.Fail<UpdateSubscription>(_exchangeName, validationError);

            var symbol = request.Symbol!.GetSymbol(FormatSymbol);
            var result = await _api.ExchangeData.SubscribeToOrderBookUpdatesAsync(symbol, update => handler(
                update.ToType(
                    new SharedOrderBook(SharedQuantityType.BaseAsset, update.SequenceNumber, update.Data.Levels.Asks, update.Data.Levels.Bids))), fast: request.Limit == 5, ct: ct).ConfigureAwait(false);

            return result;
        }

        #endregion

        #region Subscribe To Incremental Order Book Updates

        public SubscribeIncrementalOrderBookOptions SubscribeIncrementalOrderBookOptions { get; } = new SubscribeIncrementalOrderBookOptions(_exchangeName, false, [20], SharedOrderBookSubscriptionType.SnapshotThenIncremental)
        {
        };
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToIncrementalOrderBookUpdatesAsync(SubscribeOrderBookRequest request, Action<DataEvent<SharedIncrementalOrderBook>> handler, CancellationToken ct)
        {
            var validationError = SubscribeIncrementalOrderBookOptions.ValidateRequest(request, this);
            if (validationError != null)
                return WebSocketResult.Fail<UpdateSubscription>(_exchangeName, validationError);

            var symbol = request.Symbol!.GetSymbol(FormatSymbol);
            var result = await _api.ExchangeData.SubscribeToIncrementalOrderBookUpdatesAsync(
                symbol,
                update =>
                {
                    if (update.Data.SnapshotUpdate != null)
                    {
                        handler(update.ToType(
                            new SharedIncrementalOrderBook(
                                SharedQuantityType.BaseAsset,
                                null,
                                update.Data.SnapshotUpdate.Timestamp.Ticks,
                                update.Data.SnapshotUpdate.Levels.Asks,
                                update.Data.SnapshotUpdate.Levels.Bids
                                )
                            {
                            }));
                    }
                    else
                    {
                        handler(update.ToType(
                            new SharedIncrementalOrderBook(
                                SharedQuantityType.BaseAsset,
                                null,
                                update.Data.DeltaUpdate!.Timestamp.Ticks,
                                update.Data.DeltaUpdate.Levels.Asks,
                                update.Data.DeltaUpdate.Levels.Bids
                                )
                            {
                                AdditionalData = new Dictionary<string, object>
                                {
                                    { "RemoveLevels", update.Data.DeltaUpdate.RemoveLevels }
                                }
                            }));
                    }
                }, ct: ct).ConfigureAwait(false);

            return result;
        }

        #endregion
    }
}
