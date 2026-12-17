using System.Linq;
using ArrowOut.Data;
using ArrowOut.Editor;
using NUnit.Framework;

namespace ArrowOut.Tests
{
    /// <summary>The game reads only the catalog at startup and each level on demand; the Editor keeps the catalog in sync with the folder and blocks broken levels.</summary>
    public class LevelCatalogTests
    {
        [Test]
        public void Catalog_MatchesLevelsFolder() =>
            Assert.That(LevelRepository.ListAll().Select(f => f.FileName),
                Is.EqualTo(LevelCatalogFile.NamesOnDisk()), "catalog out of sync with the Levels folder, run Arrow Out/Check Levels");

        [Test]
        public void ListAll_DoesNotReadLevels_UntilDataIsUsed()
        {
            var levels = LevelRepository.ListAll();
            Assert.That(levels.Any(f => f.IsLoaded), Is.False);

            Assert.That(levels[0].Data, Is.Not.Null);
            Assert.That(levels[0].IsLoaded, Is.True);
            Assert.That(levels.Skip(1).Any(f => f.IsLoaded), Is.False, "only the level in use is read");
        }

        [Test]
        public void CatalogText_IsSortedOneNamePerLine()
        {
            string text = LevelRepository.CatalogText(new[] { "level_10", "level_02", "level_01" });
            Assert.That(text, Is.EqualTo("level_01\nlevel_02\nlevel_10\n"));
            Assert.That(LevelRepository.ReadCatalog("level_01\r\n\n level_02 \n"), Is.EqualTo(new[] { "level_01", "level_02" }));
        }

        [Test]
        public void MissingFile_ReportsReadError()
        {
            var f = new LevelFile("mat", () => null); // as when the catalog names a file that no longer exists
            Assert.That(f.Data, Is.Null);
            Assert.That(f.ReadError, Does.Contain("Không tìm thấy"));
        }

        [Test]
        public void RealLevels_HaveNoProblems() => Assert.That(LevelChecks.AllProblems(), Is.Empty);

        [Test]
        public void Problems_CatchBrokenJson_RuleErrors_AndUnknownColors()
        {
            Assert.That(LevelChecks.Problems(LevelRepository.Parse("hong", "{ \"width\": ")), Has.Count.EqualTo(1));

            // Two arrows on the same cell.
            const string overlap = @"{ ""width"": 4, ""height"": 4, ""timeLimit"": 30, ""arrows"": [
                { ""id"": ""a1"", ""x"": 0, ""y"": 0, ""path"": ""RR"", ""color"": ""blue"" },
                { ""id"": ""a2"", ""x"": 1, ""y"": 0, ""path"": ""U"", ""color"": ""red"" } ] }";
            Assert.That(LevelChecks.Problems(LevelRepository.Parse("de", overlap)), Is.Not.Empty);

            const string badColor = @"{ ""width"": 4, ""height"": 4, ""timeLimit"": 30, ""arrows"": [
                { ""id"": ""a1"", ""x"": 0, ""y"": 0, ""path"": ""R"", ""color"": ""khong_co"" } ] }";
            Assert.That(LevelChecks.Problems(LevelRepository.Parse("mau", badColor)), Has.Some.Contains("khong_co"));
        }
    }
}
