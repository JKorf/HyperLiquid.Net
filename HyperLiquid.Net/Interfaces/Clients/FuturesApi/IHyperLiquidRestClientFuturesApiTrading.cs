using System.Threading.Tasks;
using System.Threading;
using CryptoExchange.Net.Objects;
using HyperLiquid.Net.Enums;
using HyperLiquid.Net.Interfaces.Clients.BaseApi;
using System;

namespace HyperLiquid.Net.Interfaces.Clients.FuturesApi
{
    /// <summary>
    /// HyperLiquid futures trading endpoints, placing and managing orders.
    /// </summary>
    /// <see cref="IHyperLiquidRestClientTrading"/>
    public interface IHyperLiquidRestClientFuturesApiTrading : IHyperLiquidRestClientTrading
    {
        /// <summary>
        /// Set leverage for a symbol
        /// <para>
        /// Docs:<br />
        /// <a href="https://hyperliquid.gitbook.io/hyperliquid-docs/for-developers/api/exchange-endpoint#update-leverage" /><br />
        /// Endpoint:<br />
        /// POST /exchange (type: updateLeverage)
        /// </para>
        /// </summary>
        /// <param name="symbol">Symbol name, for example "ETH"</param>
        /// <param name="leverage">["<c>leverage</c>"] New leverage</param>
        /// <param name="marginType">Margin type</param>
        /// <param name="vaultAddress">["<c>vaultAddress</c>"] Vault address</param>
        /// <param name="expireAfter">["<c>expiresAfter</c>"] Timestamp after which the request expires and is rejected by the server</param>
        /// <param name="ct">Cancellation token</param>
        Task<HttpResult> SetLeverageAsync(
            string symbol,
            int leverage,
            MarginType marginType,
            string? vaultAddress = null, 
            DateTime? expireAfter = null,
            CancellationToken ct = default);

        /// <summary>
        /// Add or remove margin from isolated position
        /// <para>
        /// Docs:<br />
        /// <a href="https://hyperliquid.gitbook.io/hyperliquid-docs/for-developers/api/exchange-endpoint#update-isolated-margin" /><br />
        /// Endpoint:<br />
        /// POST /exchange (type: updateIsolatedMargin)
        /// </para>
        /// </summary>
        /// <param name="symbol">Symbol name, for example "ETH"</param>
        /// <param name="updateValue">["<c>ntli</c>"] Amount of USD margin to add (positive) or remove (negative), for example 1.5 for 1.5 USD</param>
        /// <param name="vaultAddress">["<c>vaultAddress</c>"] Vault address</param>
        /// <param name="expireAfter">["<c>expiresAfter</c>"] Timestamp after which the request expires and is rejected by the server</param>
        /// <param name="ct">Cancellation token</param>
        Task<HttpResult> UpdateIsolatedMarginAsync(
            string symbol,
            decimal updateValue,
            string? vaultAddress = null, 
            DateTime? expireAfter = null, 
            CancellationToken ct = default);
    }
}
