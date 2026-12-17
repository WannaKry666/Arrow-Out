using System.Collections.Generic;
using System.Linq;
using ArrowOut.Core;
using ArrowOut.Data;
using NUnit.Framework;
using UnityEngine;

namespace ArrowOut.Tests
{
    public class LevelWriterTests
    {
        static IEnumerable<TestCaseData> Files() =>
            Resources.LoadAll<TextAsset>("Levels").Select(t => new TestCaseData(t.name, t.text).SetName("Rewrite_" + t.name));

        // Opening and saving a level without changes must keep the file identical byte for byte.
        [TestCaseSource(nameof(Files))]
        public void Rewrite_KeepsFileUnchanged(string name, string text)
        {
            string original = text.Replace("\r\n", "\n");
            LevelData d = LevelRepository.Parse(name, original).Data;
            Assert.That(LevelWriter.ToJson(d), Is.EqualTo(original));
        }

        [Test]
        public void RoundTrip_KeepsEveryField()
        {
            LevelData d = Make.Level(5, 4, Make.Arrow("a1", 1, 1, "RRU"), Make.Arrow("a2", 0, 3, "D"));
            d.name = "Có \"ngoặc\" và \\ gạch";
            d.tip = "Dòng 1\nDòng 2";
            d.guide = true;
            d.timeLimit = 72.5f;
            d.gold = 35;
            d.arrows[0].color = "blue";

            LevelData back = LevelRepository.Parse("x", LevelWriter.ToJson(d)).Data;

            Assert.That((back.name, back.tip, back.guide), Is.EqualTo((d.name, d.tip, true)));
            Assert.That((back.width, back.height, back.timeLimit, back.hearts, back.gold),
                Is.EqualTo((5, 4, 72.5f, d.hearts, 35)));
            Assert.That(back.arrows.Select(a => (a.id, a.x, a.y, a.path, a.color)),
                Is.EqualTo(d.arrows.Select(a => (a.id, a.x, a.y, a.path, a.color ?? ""))));
        }

        [Test]
        public void OptionalFields_AreLeftOut()
        {
            string json = LevelWriter.ToJson(Make.Level(3, 3, Make.Arrow("a1", 0, 0, "R")));
            Assert.That(json, Does.Not.Contain("\"tip\""));
            Assert.That(json, Does.Not.Contain("\"guide\""));
            Assert.That(json, Does.Not.Contain("\"gold\""), "no gold field means the default in GameConfig");
        }

        [Test]
        public void EmptyLevel_WritesEmptyArray()
        {
            string json = LevelWriter.ToJson(Make.Level(3, 3));
            Assert.That(json, Does.Contain("\"arrows\": []"));
            Assert.That(LevelRepository.Parse("x", json).Data.arrows, Is.Empty);
        }
    }
}
