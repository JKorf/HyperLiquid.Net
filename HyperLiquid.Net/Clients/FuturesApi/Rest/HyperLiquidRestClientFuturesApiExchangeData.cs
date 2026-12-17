using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CryptoExchange.Net.Objects;
using Microsoft.Extensions.Logging;
using HyperLiquid.Net.Objects.Models;
using System.Linq;
using HyperLiquid.Net.Clients.BaseApi;
using HyperLiquid.Net.Interfaces.Clients.FuturesApi;
using CryptoExchange.Net.Objects.Errors;
using System.Net;
using HyperLiquid.Net.Utils;
using System.Collections.Generic;

namespace HyperLiquid.Net.Clients.FuturesApi
{
    /// <inheritdoc />
    internal class HyperLiquidRestClientFuturesApiExchangeData : HyperLiquidRestClientApiExchangeData, IHyperLiquidRestClientFuturesApiExchangeData
    {
        private readonly HyperLiquidRestClientFuturesApi _baseClient;
        private static readonly RequestDefinitionCache _definitions = new RequestDefinitionCache();

        internal HyperLiquidRestClientFuturesApiExchangeData(ILogger logger, HyperLiquidRestClientFuturesApi baseClient) : base(logger, baseClient)
        {
            _baseClient = baseClient;
        }

        public async Task<HttpResult<HyperLiquidPerpDex[]>> GetPerpDexesAsync(CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpDexs" }
            };
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            var result = await _baseClient.SendAsync<HyperLiquidPerpDex[]>(request, parameters, ct).ConfigureAwait(false);

            return result;
        }

        public async Task<HttpResult<HyperLiquidFuturesDexInfo[]>> GetExchangeInfoAllDexesAsync(CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "allPerpMetas" }
            };
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            var result = await _baseClient.SendAsync<HyperLiquidFuturesExchangeInfo[]>(request, parameters, ct).ConfigureAwait(false);
            if (!result.Success)
                return HttpResult.Fail<HyperLiquidFuturesDexInfo[]>(result);

            for (var j = 0; j < result.Data.Length; j++)
            {
                var data = result.Data[j];
                for (var i = 0; i < data.Symbols.Length; i++)
                {
                    var symbol = data.Symbols.ElementAt(i);
                    symbol.Index = i;
                    if (symbol.MarginTableId < 50)
                    {
                        symbol.MarginTable = new HyperLiquidMarginTableEntry
                        {
                            MarginTiers = [
                                new HyperLiquidMarginTableTier {
                                LowerBound = 0,
                                MaxLeverage = symbol.MarginTableId
                            }
                            ]
                        };
                    }
                    else
                    {
                        symbol.MarginTable = data.MarginTables.Single(x => x.Id == symbol.MarginTableId).Table;
                    }
                }
            }

            var results = new List<HyperLiquidFuturesDexInfo>();
            for(var i = 0; i < result.Data.Length; i++)
            {
                var data = result.Data[i];
                var symbolName = data.Symbols.FirstOrDefault()?.Name;
                var collateralTokenName = await HyperLiquidUtils.GetAssetNameByIndexAsync(_baseClient.BaseClient, data.CollateralToken).ConfigureAwait(false);
                results.Add(new HyperLiquidFuturesDexInfo
                {
                    Name = symbolName?.Contains(':') == true ? symbolName.Split(':')[0] : "default",
                    Symbols = data.Symbols,
                    CollateralTokenIndex = data.CollateralToken,
                    CollateralToken = collateralTokenName.Data,
                    Index = i
                });
            }

            return HttpResult.Ok(result, results.ToArray());
        }

        #region Get Futures Exchange Info

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidFuturesDexInfo>> GetExchangeInfoAsync(string? dex = null, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "meta" }
            };
            parameters.Add("dex", dex);

            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            var result = await _baseClient.SendAsync<HyperLiquidFuturesExchangeInfo>(request, parameters, ct).ConfigureAwait(false);
            if (!result.Success)
                return HttpResult.Fail<HyperLiquidFuturesDexInfo>(result);

            for (var i = 0; i < result.Data.Symbols.Count(); i++)
            {
                var symbol = result.Data.Symbols.ElementAt(i);
                symbol.Index = i;
                if (symbol.MarginTableId < 50)
                {
                    symbol.MarginTable = new HyperLiquidMarginTableEntry
                    {
                        MarginTiers = [
                            new HyperLiquidMarginTableTier {
                                LowerBound = 0,
                                MaxLeverage = symbol.MarginTableId
                            }
                        ]
                    };
                }
                else
                {
                    symbol.MarginTable = result.Data.MarginTables.Single(x => x.Id == symbol.MarginTableId).Table;
                }
            }

            var symbolName = result.Data.Symbols.FirstOrDefault()?.Name;
            var collateralTokenName = await HyperLiquidUtils.GetAssetNameByIndexAsync(_baseClient.BaseClient, result.Data.CollateralToken).ConfigureAwait(false);
            var info = new HyperLiquidFuturesDexInfo
            {
                Name = symbolName?.Contains(':') == true ? symbolName.Split(':')[0] : "default",
                Symbols = result.Data.Symbols,
                CollateralTokenIndex = result.Data.CollateralToken,
                CollateralToken = collateralTokenName.Data
            }; 

            return HttpResult.Ok(result, info);
        }

        #endregion

        #region Get Futures Exchange Info And Tickers

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidFuturesExchangeInfoAndTickers>> GetExchangeInfoAndTickersAsync(string? dex = null, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "metaAndAssetCtxs" }
            };
            parameters.Add("dex", dex);

            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            var result = await _baseClient.SendAsync<HyperLiquidFuturesExchangeInfoAndTickers>(request, parameters, ct).ConfigureAwait(false);
            if (!result.Success)
                return result;

            for (var i = 0; i < result.Data.ExchangeInfo.Symbols.Count(); i++)
                result.Data.ExchangeInfo.Symbols.ElementAt(i).Index = i;

            for (var i = 0; i < result.Data.Tickers.Count(); i++)
                result.Data.Tickers.ElementAt(i).Symbol = result.Data.ExchangeInfo.Symbols.ElementAt(i).Name;

            return result;
        }

        #endregion

        #region Get Funding Rate History

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidFundingRate[]>> GetFundingRateHistoryAsync(string symbol, DateTime startTime, DateTime? endTime = null, CancellationToken ct = default)
        {
            var innerParameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings);
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "fundingHistory" },
            };
            parameters.Add("coin", symbol);
            parameters.Add("startTime", startTime);
            parameters.Add("endTime", endTime);

            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            var result = await _baseClient.SendAsync<HyperLiquidFundingRate[]>(request, parameters, ct).ConfigureAwait(false);
            if (result.ResponseStatusCode == (HttpStatusCode)500 && result.Error?.ErrorType == ErrorType.Unknown)
                return HttpResult.Fail<HyperLiquidFundingRate[]>(result, new ServerError(new ErrorInfo(ErrorType.UnknownSymbol, "Symbol not found")));

            return result;
        }

        #endregion

        #region Get Futures Symbols At Max Open Interest

        /// <inheritdoc />
        public async Task<HttpResult<string[]>> GetSymbolsAtMaxOpenInterestAsync(string? dex = null, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpsAtOpenInterestCap" },
            };
            parameters.Add("dex", dex);
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            return await _baseClient.SendAsync<string[]>(request, parameters, ct).ConfigureAwait(false);
        }

        #endregion

        #region Get Perp DEX Market Limits

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidPerpDexLimit>> GetPerpDexMarketLimitsAsync(string? dex = null, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpDexLimits" },
            };
            parameters.Add("dex", dex);
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            return await _baseClient.SendAsync<HyperLiquidPerpDexLimit>(request, parameters, ct).ConfigureAwait(false);
        }

        #endregion

        #region Get Perp Market Status

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidPerpDexStatus>> GetPerpDexMarketStatusAsync(string? dex = null, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpDexStatus" },
            };
            parameters.Add("dex", dex);
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            return await _baseClient.SendAsync<HyperLiquidPerpDexStatus>(request, parameters, ct).ConfigureAwait(false);
        }

        #endregion

        #region Get Perp Annotation

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidAnnotation>> GetPerpAnnotationAsync(string asset, CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpAnnotation" },
                { "coin", asset }
            };
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            return await _baseClient.SendAsync<HyperLiquidAnnotation>(request, parameters, ct).ConfigureAwait(false);
        }

        #endregion

        #region Get Perp Categories

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidCategory[]>> GetPerpCategoriesAsync(CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpCategories" },
            };
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            return await _baseClient.SendAsync<HyperLiquidCategory[]>(request, parameters, ct).ConfigureAwait(false);
        }

        #endregion

        #region Get Perp Market Status

        /// <inheritdoc />
        public async Task<HttpResult<HyperLiquidPerpAnnotation[]>> GetPerpConciseAnnotationsAsync(CancellationToken ct = default)
        {
            var parameters = new Parameters(HyperLiquidExchange._parameterSerializationSettings)
            {
                { "type", "perpConciseAnnotations" },
            };
            var request = _definitions.GetOrCreate(HttpMethod.Post, _baseClient.BaseAddress, "info", HyperLiquidExchange.RateLimiter.HyperLiquidRest, 20, false);
            return await _baseClient.SendAsync<HyperLiquidPerpAnnotation[]>(request, parameters, ct).ConfigureAwait(false);
        }

        #endregion
    }
}
