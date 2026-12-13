using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Swade.Tests
{
    public class TableTests
    {
        class Fixed : Random
        {
            readonly Queue<int> values;
            public Fixed(params int[] values)
            {
                this.values = new Queue<int>(values);
            }
            public override int Next(int min, int max)
            {
                int n = values.Dequeue();
                Assert.That(n, Is.InRange(min, max - 1));
                return n;
            }
        }
        World s; Character c; Player gm, user; Table table;
        [SetUp]
        public void Init()
        {
            s = new World();
            gm = new Player { host = true, name = "Иван" };
            user = new Player { name = "Иван" };
            c = new Character { name = "Герой" };
            s.characters.Add(c);
            s.players.AddRange(new[] { gm, user });
            table = new Table(s, (_, __) => true, new Random(12));
            table.Apply(new Command("place", c.id, "token", text: "Knight"), gm);
        }
        [Test]
        public void Expression()
        {
            var r = new Rolls(new Fixed(3, 5, 6, 2, 4));
            Assert.AreEqual(9, r.Expression("2d6+1", 4, false, out _));
            Assert.AreEqual(12, r.Expression("Str+d8", 6, false, out _));
        }
        [TestCase("2d6xyz")]
        [TestCase("2d1")]
        [TestCase("99d20")]
        [TestCase("d6++1")]
        [TestCase("")]
        public void Malformed(string expr) => Assert.Throws<InvalidMove>(() => table.rolls.Expression(expr, 6, false, out _));
        [Test]
        public void Explosion()
        {
            var r = new Rolls(new Fixed(6, 6, 3));
            Assert.AreEqual(15, r.Expression("d6!", 4, false, out var description));
            StringAssert.Contains("6+6+3", description);
        }
        [Test]
        public void WildAndRaises()
        {
            var r = new Rolls(new Fixed(2, 6, 6, 2)).Trait(c, "Vigor");
            Assert.IsTrue(r.Success);
            Assert.AreEqual(14, r.total);
            Assert.AreEqual(2, r.Raises);
        }
        [Test]
        public void CriticalOverridesBonus()
        {
            var r = new Rolls(new Fixed(1, 1)).Trait(c, "Vigor", 10);
            Assert.IsTrue(r.critical);
            Assert.IsFalse(r.Success);
        }
        [Test]
        public void CoreSkillsAndCost()
        {
            Assert.AreEqual(0, c.SkillPoints);
            table.Apply(new Command("stat", c.id, "Fighting", 8), gm);
            Assert.AreEqual(5, c.SkillPoints);
            Assert.AreEqual(6, c.Parry);
            Assert.AreEqual(4, c.Toughness);
        }
        [Test]
        public void Equipment()
        {
            table.Apply(new Command("give", c.id, "shield", 2, "Щит"), gm);
            table.Apply(new Command("equip", c.id, c.bag[0].id), gm);
            Assert.AreEqual(4, c.Parry);
            table.Apply(new Command("give", c.id, "weapon", 0, "Меч двуручный"), gm);
            table.Apply(new Command("equip", c.id, c.bag[1].id), gm);
            Assert.AreEqual(0, c.Shield);
            Assert.AreEqual(2, c.Parry);
        }
        [Test]
        public void ShockThenWound()
        {
            var fight = new Combat(s, table.rolls);
            fight.Damage(c, 4, 0);
            Assert.IsTrue(c.shaken);
            fight.Damage(c, 4, 0);
            Assert.AreEqual(1, s.damage.wounds);
            Assert.Throws<InvalidMove>(() => fight.Damage(c, 8, 0));
            table.Apply(new Command("accept", c.id), gm);
            Assert.AreEqual(1, c.wounds);
            Assert.AreEqual(5, c.Pace);
        }
        [Test]
        public void PierceOnlyArmor()
        {
            var fight = new Combat(s, table.rolls);
            c.bag.Add(new Item { slot = "armor", worn = true, rating = 3 });
            fight.Damage(c, 5, 1);
            Assert.IsFalse(c.shaken);
            fight.Damage(c, 4, 20);
            Assert.IsTrue(c.shaken);
            Assert.AreEqual(0, c.wounds);
        }
        [Test]
        public void SpendAndSoak()
        {
            var t = new Table(s, (_, __) => true, new Fixed(3, 5));
            t.Apply(new Command("damage", c.id, n: 8), gm);
            t.Apply(new Command("soak", c.id), gm);
            Assert.AreEqual(2, c.bennies);
            Assert.AreEqual(0, c.wounds);
            Assert.IsFalse(c.shaken);
        }
        [Test]
        public void InitiativeGroupsAndOrder()
        {
            for (int i = 0; i < 45; i++)
            {
                var h = new Character { name = "Скелет", wild = i >= 2 };
                s.characters.Add(h);
                s.pieces.Add(new Piece { sheet = h.id });
            }
            table.Apply(new Command("start"), gm);
            var cards = s.battle.slots.Select(x => x.card).ToList();
            Assert.AreEqual(45, cards.Distinct().Count());
            Assert.AreEqual(9, s.battle.deck.Count);
            CollectionAssert.AreEqual(cards.OrderByDescending(i => i), cards);
            table.Apply(new Command("start"), gm);
            Assert.AreEqual(2, s.battle.round);
            Assert.AreEqual(0, Initiative.Image(3));
            Assert.AreEqual(39, Initiative.Image(0));
        }
        [Test]
        public void JokerForcesShuffle()
        {
            s.battle.deck = new List<int> { 53, 1 };
            table.Apply(new Command("start"), gm);
            Assert.IsTrue(c.joker);
            Assert.IsTrue(s.battle.shuffle);
            table.Apply(new Command("next"), gm);
            Assert.AreEqual(53, s.battle.deck.Count);
        }
        [Test]
        public void OwnershipAndLock()
        {
            var move = new Command("move", s.pieces[0].id) { x = 3, z = 1 };
            Assert.Throws<InvalidMove>(() => table.Apply(move, user));
            c.owner = user.id;
            table.Apply(move, user);
            Assert.AreEqual(3.5f, s.pieces[0].x);
            Assert.Throws<InvalidMove>(() => table.Apply(new Command("adjust", c.id, "bennies", 7), user));
            s.pieces[0].locked = true;
            Assert.Throws<InvalidMove>(() => table.Apply(move, user));
            Assert.Throws<InvalidMove>(() => table.Apply(new Command("start"), user));
        }
        [Test]
        public void DeltaAndVisibility()
        {
            s.Log("Стол", "секрет", true);
            s.battle.deck.Add(5);
            var diff = new Diff();
            var client = new World();
            void Apply(Changes d) => JsonUtility.FromJson<Changes>(JsonUtility.ToJson(d)).Apply(client);
            Apply(diff.Take(s, false, true));
            Assert.AreEqual(0, client.log.Count);
            Assert.AreEqual(0, client.battle.deck.Count);
            s.pieces[0].x = 4;
            var delta = diff.Take(s, false);
            Assert.AreEqual(1, delta.pieces.Count);
            Assert.AreEqual(0, delta.characters.Count);
            Apply(delta);
            Assert.AreEqual(4, client.pieces[0].x);
            s.pieces[0].hidden = true;
            Apply(diff.Take(s, false));
            Assert.IsEmpty(client.pieces);
        }
        [Test]
        public void SaveRoundTripAndCorruption()
        {
            string dir = Path.Combine(Path.GetTempPath(), "SWADE-Test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var files = new Campaigns(dir);
                table.Apply(new Command("start"), gm);
                files.Write(s, "test");
                var restored = files.Read("test");
                Assert.AreEqual(c.id, restored.characters[0].id);
                CollectionAssert.AreEqual(s.battle.deck, restored.battle.deck);
                Assert.AreEqual(s.battle.Current.card, restored.battle.Current.card);
                var path = Path.Combine(dir, "Campaigns", "test.json");
                File.WriteAllText(path, "{}");
                Assert.Throws<InvalidMove>(() => files.Read("test"));
                Assert.Throws<InvalidMove>(() => files.Write(s, "../invalid"));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }
    }
}
