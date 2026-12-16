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
        // Tự quét thư mục nên màn mới thêm cũng được kiểm tra mà không sửa test.
        static IEnumerable<TestCaseData> Files() =>
            LevelRepository.LoadAll().Select(f => new TestCaseData(f).SetName("LevelFile_" + f.FileName));

        [TestCaseSource(nameof(Files))]
        public void LevelFile_IsValid_AndCanBeWonByFollowingHints(LevelFile file)
        {
            Assert.That(file.ReadError, Is.Null);
            Assert.That(LevelValidator.Validate(file.Data).Errors, Is.Empty);
            foreach (ArrowData arrow in file.Data.arrows)
                Assert.That(GameConfig.Current.HasArrowColor(arrow.color), $"{arrow.id}: không có màu \"{arrow.color}\"");

            file.Data.hints = int.MaxValue;
            GameSession s = Make.Playing(file.Data);
            while (s.State == GameState.Playing)
                Assert.That(s.Tap(s.UseHint().Arrows[0].Head, out _), Is.EqualTo(TapResult.Escaped));
            Assert.That(s.State, Is.EqualTo(GameState.Won));
        }

        [Test]
        public void Folder_HasLevels() => Assert.That(LevelRepository.LoadAll(), Is.Not.Empty);

        [Test]
        public void Json_ReadsEveryField()
        {
            const string json = @"{ ""name"": ""Ví dụ"", ""width"": 5, ""height"": 5, ""timeLimit"": 60, ""hints"": 2, ""tip"": ""Nhắc"", ""guide"": true,
                ""arrows"": [ { ""id"": ""a1"", ""x"": 1, ""y"": 1, ""path"": ""RRU"", ""color"": ""blue"" },
                              { ""id"": ""a2"", ""x"": 4, ""y"": 3, ""path"": ""LLL"", ""color"": ""red"" },
                              { ""id"": ""a3"", ""x"": 0, ""y"": 0, ""path"": ""R"", ""color"": ""green"" } ],
                ""links"": [ { ""a"": ""a1"", ""b"": ""a3"" } ],
                ""corners"": [ { ""x"": 4, ""y"": 0, ""open"": ""LU"" } ],
                ""pipes"": [ { ""x"": 0, ""y"": 4, ""path"": ""R"" } ] }";
            LevelData d = LevelRepository.Parse("vd", json).Data;

            Assert.That(d.name, Is.EqualTo("Ví dụ"));
            Assert.That((d.width, d.height, d.timeLimit, d.hints), Is.EqualTo((5, 5, 60f, 2)));
            Assert.That(d.hearts, Is.EqualTo(3), "không ghi hearts thì mặc định 3");
            Assert.That((d.tip, d.guide), Is.EqualTo(("Nhắc", true)));
            Assert.That(d.arrows[0].color, Is.EqualTo("blue"));
            Assert.That(d.links[0].b, Is.EqualTo("a3"));
            Assert.That(d.corners[0].open, Is.EqualTo("LU"));
            Assert.That(d.pipes[0].path, Is.EqualTo("R"));

            // Ví dụ trong PLAN.md: a2 chặn cả a1 và a3.
            LevelReport r = LevelValidator.Validate(d);
            Assert.That(r.Errors, Is.Empty);
            Assert.That((r.InitiallyFree, r.LongestChain), Is.EqualTo((1, 2)));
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
