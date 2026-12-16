using CryptoExchange.Net.Objects;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using HyperLiquid.Net.Objects.Options;
using HyperLiquid.Net.Clients.BaseApi;
using HyperLiquid.Net.Interfaces.Clients.SpotApi;
using HyperLiquid.Net.Interfaces.Clients;

namespace HyperLiquid.Net.Clients.SpotApi
{
    /// <inheritdoc cref="IHyperLiquidRestClientSpotApi" />
    internal partial class HyperLiquidRestClientSpotApi : HyperLiquidRestClientApi, IHyperLiquidRestClientSpotApi
    {
        #region fields 
        private readonly Lazy<HyperLiquidRestClientSpotSharedApi> _sharedApi;
        internal new HyperLiquidRestOptions ClientOptions => (HyperLiquidRestOptions)base.ClientOptions;
        #endregion

        #region Api clients
        /// <inheritdoc />
        public IHyperLiquidRestClientSpotApiAccount Account { get; }
        /// <inheritdoc />
        public IHyperLiquidRestClientSpotApiExchangeData ExchangeData { get; }
        /// <inheritdoc />
        public IHyperLiquidRestClientSpotApiTrading Trading { get; }
        #endregion

        #region constructor/destructor
        internal HyperLiquidRestClientSpotApi(ILoggerFactory? loggerFactory, HyperLiquidRestClient baseClient, HttpClient? httpClient, HyperLiquidRestOptions options)
            : base(loggerFactory, baseClient, httpClient, options, options.SpotOptions)
        {
            Account = new HyperLiquidRestClientSpotApiAccount(this);
            ExchangeData = new HyperLiquidRestClientSpotApiExchangeData(_logger, this);
            Trading = new HyperLiquidRestClientSpotApiTrading(_logger, this);

            _sharedApi = new(() => new HyperLiquidRestClientSpotSharedApi(this));
        }
        #endregion

        /// <inheritdoc />
        protected override Task<HttpResult<DateTime>> GetServerTimestampAsync() => throw new NotImplementedException();

        /// <inheritdoc />
        public IHyperLiquidRestClientSpotApiShared SharedClient => _sharedApi.Value;
        /// <inheritdoc />
        public IHyperLiquidRestClientSpotSharedApi SharedApi => _sharedApi.Value;

    }
}
