using System;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class WalletTests
    {
        [Test]
        public void Spend_TakesPrice_OnlyWhenEnough()
        {
            var wallet = new Wallet(30);
            Assert.That(wallet.TrySpend(25), Is.True);
            Assert.That(wallet.Gold, Is.EqualTo(5));
            Assert.That(wallet.TrySpend(6), Is.False);
            Assert.That(wallet.Gold, Is.EqualTo(5), "a failed purchase changes nothing");
            Assert.That(wallet.TrySpend(5), Is.True);
            Assert.That(wallet.Gold, Is.Zero);
        }

        [Test]
        public void Changed_FiresOnlyWhenTheAmountChanges()
        {
            var wallet = new Wallet(10);
            int changes = 0;
            wallet.Changed += () => changes++;
            wallet.Add(5);        // 1
            wallet.Add(0);        // no change
            wallet.TrySpend(99);  // not enough, no change
            wallet.TrySpend(0);   // free, no change
            wallet.Set(15);       // already 15, no change
            wallet.Set(3);        // 2
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void NegativeAmounts_AreRejected()
        {
            Assert.That(new Wallet(-5).Gold, Is.Zero, "a broken save starts from 0");
            var wallet = new Wallet(10);
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Add(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.TrySpend(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Set(-1));
            Assert.That(wallet.CanAfford(-1), Is.False);
        }

        [Test]
        public void Buy_PaysAndAddsBoosters_OrChangesNothing()
        {
            var wallet = new Wallet(120);
            var stock = new BoosterStock(1, 0);
            var pack = new ShopOffer(Booster.Hint, 5, 100);
            var single = new ShopOffer(Booster.Freeze, 1, 25);

            Assert.That(pack.TryBuy(wallet, stock), Is.True);
            Assert.That((wallet.Gold, stock.Hints, stock.Freezes), Is.EqualTo((20, 6, 0)));

            Assert.That(single.TryBuy(wallet, stock), Is.False, "20 gold is not enough for 25");
            Assert.That((wallet.Gold, stock.Hints, stock.Freezes), Is.EqualTo((20, 6, 0)));

            wallet.Add(5);
            Assert.That(single.TryBuy(wallet, stock), Is.True);
            Assert.That((wallet.Gold, stock.Hints, stock.Freezes), Is.EqualTo((0, 6, 1)));
        }

        [Test]
        public void Buy_EmptyOffer_IsRejected()
        {
            var wallet = new Wallet(100);
            Assert.Throws<InvalidOperationException>(() => new ShopOffer(Booster.Hint, 0, 10).TryBuy(wallet, new BoosterStock(0, 0)));
            Assert.That(wallet.Gold, Is.EqualTo(100));
        }
    }
}
