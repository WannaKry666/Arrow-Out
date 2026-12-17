using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArrowOut.Game;
using NUnit.Framework;
using UnityEngine;

namespace ArrowOut.Tests
{
    /// <summary>Every key the code uses exists in Resources/Texts/vi.txt, and the file holds no unused keys.</summary>
    public class GameTextTests
    {
        static IEnumerable<string> CodeKeys() =>
            typeof(GameText).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral && f.Name != nameof(GameText.Resource))
                .Select(f => (string)f.GetRawConstantValue());

        static Dictionary<string, string> FileTexts() =>
            GameText.Parse(Resources.Load<TextAsset>(GameText.Resource).text);

        [Test]
        public void EveryKeyHasText()
        {
            var missing = CodeKeys().Except(FileTexts().Keys).ToList();
            Assert.That(missing, Is.Empty, "keys missing from the text file");
        }

        [Test]
        public void NoUnusedTexts()
        {
            var unused = FileTexts().Keys.Except(CodeKeys()).ToList();
            Assert.That(unused, Is.Empty, "keys in the text file that no code uses");
        }

        [Test]
        public void TextsFormatWithTwoValues()
        {
            foreach (var pair in FileTexts())
                Assert.DoesNotThrow(() => string.Format(pair.Value, 1, 2), pair.Key);
        }

        [Test]
        public void Parse_SkipsCommentsAndKeepsEqualsInText()
        {
            var texts = GameText.Parse("# note\n\n a = b = c \r\nbroken line\n");
            Assert.That(texts, Is.EqualTo(new Dictionary<string, string> { ["a"] = "b = c" }));
        }

        [Test]
        public void Get_FillsValues() =>
            Assert.That(GameText.Get(GameText.LevelTitle, 3), Does.Contain("3").And.Not.Contain("{"));
    }
}
