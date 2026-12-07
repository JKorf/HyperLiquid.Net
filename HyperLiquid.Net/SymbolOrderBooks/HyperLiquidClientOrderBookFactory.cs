using HyperLiquid.Net.Interfaces.Clients;
using CryptoExchange.Net.OrderBook.V2;
using CryptoExchange.Net.OrderBook.V2.Interfaces;
using CryptoExchange.Net.SharedApis;
using Microsoft.Extensions.Logging;
using System;

namespace HyperLiquid.Net.SymbolOrderBooks
{
    /// <summary>
    /// Client order book factory
    /// </summary>
    public class HyperLiquidClientOrderBookFactory : ClientOrderBookFactory, IClientOrderBookFactory
    {
        /// <summary>
        /// ctor
        /// </summary>
        public HyperLiquidClientOrderBookFactory(ILoggerFactory logger, IHyperLiquidSharedApiClient api) : base(logger, api)
        {
        }

        /// <inheritdoc />
        public override IClientOrderBook Create(SharedSymbol symbol, int? levels = null, ExchangeParameters? exchangeParameters = null)
        {
            var config = new BookConfig(levels, levels)
            {
            };
            return Create(symbol, config, exchangeParameters);
        }

        /// <inheritdoc />
        protected override IClientOrderBook Create(SharedSymbol symbol, BookConfig config, ExchangeParameters? exchangeParameters = null)
        {
            var resolvedApis = GetApis(symbol.TradingMode);
            if (resolvedApis == null)
                throw new NotSupportedException($"Trading mode {symbol.TradingMode} is not supported");

            if (resolvedApis.DepthSupport == null)
                throw new NotSupportedException($"Trading mode {symbol.TradingMode} failed to determine depth support");

            if (config.SnapshotDepth != null && !resolvedApis.DepthSupport.SnapshotDepthSupport.IsSupported(config.SnapshotDepth))
                throw new NotSupportedException($"Snapshot depth {config.SnapshotDepth} is not supported for trading mode {symbol.TradingMode}");

            if (config.IncrementalDepth != null && !resolvedApis.DepthSupport.StreamDepthSupport.IsSupported(config.IncrementalDepth) && !resolvedApis.DepthSupport.StreamDepthSupport.SupportsFullDepth)
                throw new NotSupportedException($"Incremental depth {config.IncrementalDepth} is not supported for trading mode {symbol.TradingMode}");

            return new HyperLiquidClientOrderBook(
                _logger,
                symbol,
                config,
                resolvedApis.SnapshotStreamApi,
                resolvedApis.IncrementalStreamApi,
                resolvedApis.SnapshotRequestApi,
                exchangeParameters);
        }
    }
}
