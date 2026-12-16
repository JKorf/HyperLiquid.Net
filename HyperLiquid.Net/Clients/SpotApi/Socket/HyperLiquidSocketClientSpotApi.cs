using Microsoft.Extensions.Logging;
using HyperLiquid.Net.Objects.Options;
using HyperLiquid.Net.Clients.BaseApi;
using HyperLiquid.Net.Interfaces.Clients.SpotApi;
using System;

namespace HyperLiquid.Net.Clients.SpotApi
{
    /// <summary>
    /// Client providing access to the HyperLiquid  websocket Api
    /// </summary>
    internal partial class HyperLiquidSocketClientSpotApi : HyperLiquidSocketClientApi, IHyperLiquidSocketClientSpotApi
    {
        private readonly Lazy<HyperLiquidSocketClientSpotSharedApi> _sharedApi;
        public IHyperLiquidSocketClientSpotApiAccount Account { get; }
        public IHyperLiquidSocketClientSpotApiExchangeData ExchangeData { get; }
        public IHyperLiquidSocketClientSpotApiTrading Trading { get; }

        #region constructor/destructor

        /// <summary>
        /// ctor
        /// </summary>
        internal HyperLiquidSocketClientSpotApi(ILoggerFactory? loggerFactory, HyperLiquidSocketClient baseClient, HyperLiquidSocketOptions options) :
            base(loggerFactory, baseClient, options, options.SpotOptions)
        {
            Account = new HyperLiquidSocketClientSpotApiAccount(_logger, this);
            ExchangeData = new HyperLiquidSocketClientSpotApiExchangeData(_logger, this);
            Trading = new HyperLiquidSocketClientSpotApiTrading(_logger, this);

            _sharedApi = new(() => new HyperLiquidSocketClientSpotSharedApi(this));
        }
        #endregion

        /// <inheritdoc />
        public IHyperLiquidSocketClientSpotApiShared SharedClient => _sharedApi.Value;
        /// <inheritdoc />
        public IHyperLiquidSocketClientSpotSharedApi SharedApi => _sharedApi.Value;
    }
}
