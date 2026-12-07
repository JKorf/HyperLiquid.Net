using CryptoExchange.Net.Logging.Extensions;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.OrderBook.V2;
using CryptoExchange.Net.SharedApis;
using HyperLiquid.Net.Objects.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HyperLiquid.Net.SymbolOrderBooks
{
    /// <inheritdoc />
    public class HyperLiquidClientOrderBook : ClientOrderBook
    {
        /// <inheritdoc />
        public HyperLiquidClientOrderBook(
            ILoggerFactory? logger,
            SharedSymbol symbol,
            BookConfig config,
            ISubscribeOrderBookSocket? snapshotApi = null,
            ISubscribeIncrementalOrderBookSocket? incrementalApi = null,
            IGetOrderBook? restSnapshotApi = null,
            ExchangeParameters? exchangeParameters = null)
            : base(logger, symbol, config, BookDataType.IncrementalStreamWithSnapshot, snapshotApi, incrementalApi, restSnapshotApi, exchangeParameters)
        {
        }
        
        /// <inheritdoc />
        protected override void HandleUpdate(DataEvent<SharedIncrementalOrderBook> data)
        {
            if (data.UpdateType == SocketUpdateType.Snapshot)
            {
                base.HandleUpdate(data);
                return;
            }

            // Hyperliquid sends indexes to remove before applying the new levels
            // We can't access the book here; we need to process the update via the queue
            // Add the removed asks/bid levels as negative indexes to the asks/bids to be able
            // to remove them when we process the update

            var asks = data.Data.Asks.ToDictionary(x => x.Price, x => x.Quantity);
            var bids = data.Data.Bids.ToDictionary(x => x.Price, x => x.Quantity);
            if (data.Data.AdditionalData?.TryGetValue("RemoveLevels", out var removedLevels) == true) 
            {
                var removedInfo = (HyperLiquidOrderBookRemoveLevels)removedLevels;
                foreach (var ask in removedInfo.Asks)
                    asks.Add(ask * -1, 0);
                foreach (var bid in removedInfo.Bids)
                    bids.Add(bid * -1, 0);
            }

            var sequenceNumber = data.Data.SequenceNumber ?? data.SequenceNumber;
            Enqueue(
                    new OrderBookUpdate
                    {
                        LocalDataTime = data.DataTimeLocal,
                        ServerDataTime = data.DataTime,
                        StartSequenceNumber = sequenceNumber!.Value,
                        EndSequenceNumber = sequenceNumber.Value,
                        Asks = asks,
                        Bids = bids
                    });
        }

        /// <summary>
        /// Apply updates
        /// </summary>
        protected override void ApplyUpdates(
            IDictionary<decimal, decimal> bids,
            IDictionary<decimal, decimal> asks,
            out int minUpdatedBidIndex,
            out int minUpdatedAskIndex)
        {
            minUpdatedBidIndex = int.MaxValue;
            minUpdatedAskIndex = int.MaxValue;

            // Before applying the updated levels we first need to remove index
            foreach (var removeBid in bids.Where(x => x.Key <= 0).OrderBy(x => x.Key).ToList())
            {
                var index = (int)Math.Abs(removeBid.Key);
                var value = _bids.Keys[index];
                UpdateValue(OrderBookEntryType.Bid, new KeyValuePair<decimal, decimal>(value, 0), out _);
                bids.Remove(removeBid);
                if (index < minUpdatedBidIndex)
                    minUpdatedBidIndex = index;
            }

            foreach (var removeAsk in asks.Where(x => x.Key <= 0).OrderBy(x => x.Key).ToList())
            {
                var index = (int)Math.Abs(removeAsk.Key);
                var value = _asks.Keys[index];
                UpdateValue(OrderBookEntryType.Ask, new KeyValuePair<decimal, decimal>(value, 0), out _);
                asks.Remove(removeAsk);
                if (index < minUpdatedAskIndex)
                    minUpdatedAskIndex = index;
            }

            foreach (var entry in bids)
            {
                UpdateValue(OrderBookEntryType.Bid, entry, out var updatedBidIndex);
                if (updatedBidIndex != null && updatedBidIndex < minUpdatedBidIndex)
                    minUpdatedBidIndex = updatedBidIndex.Value;
            }

            foreach (var entry in asks)
            {
                UpdateValue(OrderBookEntryType.Ask, entry, out var updatedAskIndex);
                if (updatedAskIndex != null && updatedAskIndex < minUpdatedAskIndex)
                    minUpdatedAskIndex = updatedAskIndex.Value;
            }
        }
    }
}
