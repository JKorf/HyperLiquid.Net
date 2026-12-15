using HyperLiquid.Net.Objects.Models;
using NUnit.Framework;
using System.Text.Json;

namespace HyperLiquid.Net.UnitTests
{
    [TestFixture()]
    public class HyperLiquidAccountLedgerTests
    {
        [Test]
        public void AccountLedger_ParsesWithdrawDelta()
        {
            var json = "[{\"time\":1737370449463,\"hash\":\"0x01\",\"delta\":{\"type\":\"withdraw\",\"usdc\":\"10.5\",\"nonce\":1737370449000,\"fee\":\"1.0\"}},"
                + "{\"time\":1737370449464,\"hash\":\"0x02\",\"delta\":{\"type\":\"deposit\",\"usdc\":\"97.142685\"}}]";

            var ledger = JsonSerializer.Deserialize<HyperLiquidAccountLedger>(json, HyperLiquidExchange._serializerContext);

            Assert.That(ledger, Is.Not.Null);
            Assert.That(ledger!.Withdrawals, Has.Length.EqualTo(1));
            Assert.That(ledger.Withdrawals[0].Data.Usdc, Is.EqualTo(10.5m));
            Assert.That(ledger.Withdrawals[0].Data.Nonce, Is.EqualTo(1737370449000L));
            Assert.That(ledger.Withdrawals[0].Data.Fee, Is.EqualTo(1.0m));
            Assert.That(ledger.Deposits, Has.Length.EqualTo(1));
        }

        [Test]
        public void AccountLedger_SerializeRoundTrip_KeepsAllEntryTypes()
        {
            var json = "[{\"time\":1737370449463,\"hash\":\"0x01\",\"delta\":{\"type\":\"withdraw\",\"usdc\":\"10.5\",\"nonce\":1737370449000,\"fee\":\"1.0\"}},"
                + "{\"time\":1737370449464,\"hash\":\"0x02\",\"delta\":{\"type\":\"deposit\",\"usdc\":\"97.142685\"}},"
                + "{\"time\":1737370449465,\"hash\":\"0x03\",\"delta\":{\"type\":\"accountClassTransfer\",\"usdc\":\"25.0\",\"toPerp\":true}},"
                + "{\"time\":1737370449466,\"hash\":\"0x04\",\"delta\":{\"type\":\"spotTransfer\",\"token\":\"USDC\",\"amount\":\"5.0\",\"usdcValue\":\"5.0\",\"user\":\"0xa\",\"destination\":\"0xb\",\"fee\":\"0.0\"}},"
                + "{\"time\":1737370449467,\"hash\":\"0x05\",\"delta\":{\"type\":\"liquidation\",\"leverageType\":\"cross\",\"accountValue\":\"100.0\",\"liquidatedPositions\":[{\"coin\":\"ETH\",\"szi\":\"-1.5\"}]}}]";

            var ledger = JsonSerializer.Deserialize<HyperLiquidAccountLedger>(json, HyperLiquidExchange._serializerContext)!;
            var serialized = JsonSerializer.Serialize(ledger, HyperLiquidExchange._serializerContext);
            var result = JsonSerializer.Deserialize<HyperLiquidAccountLedger>(serialized, HyperLiquidExchange._serializerContext)!;

            Assert.That(result.Withdrawals, Has.Length.EqualTo(1));
            Assert.That(result.Withdrawals[0].Data.Fee, Is.EqualTo(1.0m));
            Assert.That(result.Deposits, Has.Length.EqualTo(1));
            Assert.That(result.Deposits[0].Data.Usdc, Is.EqualTo(97.142685m));
            Assert.That(result.InternalTransfer, Has.Length.EqualTo(1));
            Assert.That(result.InternalTransfer[0].Data.ToFutures, Is.True);
            Assert.That(result.InternalTransfer[0].Data.Usdc, Is.EqualTo(25.0m));
            Assert.That(result.InternalTransfer[0].Hash, Is.EqualTo("0x03"));
            Assert.That(result.SpotTransfers, Has.Length.EqualTo(1));
            Assert.That(result.SpotTransfers[0].Data.Token, Is.EqualTo("USDC"));
            Assert.That(result.Liquidations, Has.Length.EqualTo(1));
            Assert.That(result.Liquidations[0].Data.Positions[0].Quantity, Is.EqualTo(-1.5m));
        }
    }
}
