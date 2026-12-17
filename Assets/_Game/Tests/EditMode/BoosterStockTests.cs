using System;
using ArrowOut.Core;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class BoosterStockTests
    {
        [Test]
        public void Spend_TakesOne_UntilEmpty()
        {
            var stock = new BoosterStock(1, 0);
            Assert.That(stock.TrySpend(Booster.Hint), Is.True);
            Assert.That(stock.TrySpend(Booster.Hint), Is.False);
            Assert.That(stock.TrySpend(Booster.Freeze), Is.False);
            Assert.That((stock.Hints, stock.Freezes), Is.EqualTo((0, 0)));
        }

        [Test]
        public void Changed_FiresOnlyWhenACountChanges()
        {
            var stock = new BoosterStock(1, 1);
            int changes = 0;
            stock.Changed += () => changes++;
            stock.TrySpend(Booster.Hint);   // 1
            stock.TrySpend(Booster.Hint);   // none left, no change
            stock.Add(Booster.Freeze, 2);   // 2
            stock.Add(Booster.Freeze, 0);   // no change
            stock.Set(Booster.Freeze, 3);   // already 3, no change
            Assert.That(changes, Is.EqualTo(2));
            Assert.That(stock.Count(Booster.Freeze), Is.EqualTo(3));
        }

        [Test]
        public void NegativeCounts_AreRefused()
        {
            var stock = new BoosterStock(-5, 2);
            Assert.That(stock.Hints, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => stock.Add(Booster.Hint, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => stock.Set(Booster.Freeze, -1));
        }
    }
}
