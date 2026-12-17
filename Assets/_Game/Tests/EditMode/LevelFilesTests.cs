using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using ArrowOut.Game;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    public class LevelFilesTests
    {
        // Scans the folder itself, so newly added levels are checked without editing the test.
        static IEnumerable<TestCaseData> Files() =>
            LevelRepository.ListAll().Select(f => new TestCaseData(f).SetName("LevelFile_" + f.FileName));

        [TestCaseSource(nameof(Files))]
        public void LevelFile_IsValid_AndCanBeWonByFollowingHints(LevelFile file)
        {
            Assert.That(file.ReadError, Is.Null);
            Assert.That(LevelValidator.Validate(file.Data).Errors, Is.Empty);
            foreach (ArrowData arrow in file.Data.arrows)
                Assert.That(GameConfig.Current.HasArrowColor(arrow.color), $"{arrow.id}: no color \"{arrow.color}\"");

            GameSession s = Make.Playing(file.Data, new BoosterStock(int.MaxValue, 0));
            while (s.State == GameState.Playing)
                Assert.That(s.Tap(s.UseHint().Head, out _), Is.EqualTo(TapResult.Escaped));
            Assert.That(s.State, Is.EqualTo(GameState.Won));
        }

        // Levels fill the board: every cell of the board shape holds an arrow.
        [TestCaseSource(nameof(Files))]
        public void LevelFile_FillsWholeBoard(LevelFile file)
        {
            int cells = file.Data.arrows.Sum(a => a.path.Length + 1);
            Assert.That(cells, Is.EqualTo(BoardShape.Of(file.Data).Count), "empty cells left on the board");
        }

        [Test]
        public void Folder_HasLevels() => Assert.That(LevelRepository.ListAll(), Is.Not.Empty);

        [Test]
        public void Gold_IsTheLevelsOwn_OrTheDefault()
        {
            GameConfig config = GameConfig.Current;
            Assert.That(config.GoldFor(new LevelData { gold = 7 }), Is.EqualTo(7));
            Assert.That(config.GoldFor(new LevelData { gold = 0 }), Is.Zero, "0 is a real value, not \"use the default\"");
            Assert.That(config.GoldFor(new LevelData()), Is.EqualTo(config.defaultLevelGold));
        }

        [Test]
        public void ShopOffers_AreSellable()
        {
            List<ShopOffer> offers = GameConfig.Current.shopOffers;
            Assert.That(offers, Is.Not.Empty);
            foreach (ShopOffer o in offers)
                Assert.That(o.amount >= 1 && o.price >= 0, Is.True, $"{o.booster} x{o.amount} for {o.price}");
        }

        [Test]
        public void Json_ReadsEveryField()
        {
            // "hints" is left over from when levels set the boosters; old files must still read, the field is ignored.
            const string json = @"{ ""name"": ""Ví dụ"", ""width"": 5, ""height"": 5, ""timeLimit"": 60, ""hints"": 2, ""tip"": ""Nhắc"", ""guide"": true,
                ""arrows"": [ { ""id"": ""a1"", ""x"": 1, ""y"": 1, ""path"": ""RRU"", ""color"": ""blue"" },
                              { ""id"": ""a2"", ""x"": 4, ""y"": 3, ""path"": ""LLL"", ""color"": ""red"" },
                              { ""id"": ""a3"", ""x"": 0, ""y"": 0, ""path"": ""R"", ""color"": ""green"" } ] }";
            LevelData d = LevelRepository.Parse("vd", json).Data;

            Assert.That(d.name, Is.EqualTo("Ví dụ"));
            Assert.That((d.width, d.height, d.timeLimit), Is.EqualTo((5, 5, 60f)));
            Assert.That(d.hearts, Is.EqualTo(3), "hearts defaults to 3 when missing");
            Assert.That(d.gold, Is.EqualTo(LevelData.NoGold), "no gold field: GameConfig gives the default");
            Assert.That((d.tip, d.guide), Is.EqualTo(("Nhắc", true)));
            Assert.That(d.arrows[0].color, Is.EqualTo("blue"));

            // Example from PLAN.md: a2 blocks a1, a3 is free.
            LevelReport r = LevelValidator.Validate(d);
            Assert.That(r.Errors, Is.Empty);
            Assert.That((r.InitiallyFree, r.LongestChain), Is.EqualTo((2, 2)));
        }

        [Test]
        public void Json_SyntaxError_IsReported()
        {
            LevelFile f = LevelRepository.Parse("hong", "{ \"width\": ");
            Assert.That(f.Data, Is.Null);
            Assert.That(f.ReadError, Does.Contain("JSON"));
        }
    }
}
