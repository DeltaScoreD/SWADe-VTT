using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Swade.Tests
{
    public class TableTests
    {
        World world;
        Table table;
        Player host, guest;
        Piece token;

        [SetUp]
        public void Setup()
        {
            world = new World();
            table = new Table(world, (kind, asset) => asset == "Knight", new Random(4));
            host = new Player { host = true };
            guest = new Player();
            world.players.Add(host);
            world.players.Add(guest);
            table.Apply(new Command("place", key: "token", text: "Knight"), host);
            token = world.pieces[0];
        }

        [Test]
        public void OnlyOwnerAndHostCanMoveUnlockedPiece()
        {
            var move = new Command("move", token.id) { x = 3.28f, z = -1.9f };
            Assert.Throws<InvalidMove>(() => table.Apply(move, guest));
            var give = new Command("owner", token.id, text: guest.id);
            Assert.Throws<InvalidMove>(() => table.Apply(give, guest));
            table.Apply(give, host);
            table.Apply(move, guest);
            Assert.AreEqual(3.5f, token.x);
            Assert.AreEqual(-1.5f, token.z);
            table.Apply(new Command("object", token.id, "lock"), host);
            Assert.Throws<InvalidMove>(() => table.Apply(move, guest));
            Assert.Throws<InvalidMove>(() => table.Apply(move, host));
        }

        [Test]
        public void DeckHas54UniqueCardsInOrder()
        {
            for (int i = 1; i < 54; i++) world.pieces.Add(new Piece());
            table.Apply(new Command("start"), host);
            var slots = world.battle.slots;
            CollectionAssert.AreEqual(Enumerable.Range(0, 54).Reverse(), slots.Select(s => s.card));
            Assert.AreEqual("A ♠", Initiative.Label(51));
            StringAssert.Contains("10 ♥", Initiative.Label(34));
            Assert.Throws<InvalidMove>(() => table.Apply(new Command("start"), guest));
            table.Apply(new Command("end"), host);
            Assert.IsNull(world.battle.Current);
        }

        [Test]
        public void CellSizeAndEdges()
        {
            world.board.cellSize = 2;
            table.Apply(new Command("move", token.id) { x = 3.6f, z = -90 }, host);
            Assert.AreEqual(3, token.x);
            Assert.AreEqual(-19, token.z);
            Assert.AreEqual(0, world.board.Bound(.4f, 7));
        }

        [Test]
        public void DealWithoutReplacementAndHideDeck()
        {
            world.battle.deck.AddRange(new[] { 8, 10 });
            table.Apply(new Command("start"), host);
            int first = world.battle.Current.card;
            var replica = new World();
            new Diff().Take(world, false, true).Apply(replica);
            Assert.AreEqual(0, replica.battle.deck.Count);
            Assert.AreEqual(first, replica.battle.Current.card);
            table.Apply(new Command("next"), host);
            Assert.AreNotEqual(first, world.battle.Current.card);
            Assert.AreEqual(0, world.battle.deck.Count);
        }

        [Test]
        public void SelectionTurnAndRemoval()
        {
            world.pieces.Add(new Piece());
            table.Apply(new Command("start") { ids = new[]{token.id, token.id} }, host);
            Assert.AreEqual(1, world.battle.slots.Count);
            Assert.Throws<InvalidMove>(() => table.Apply(new Command("next"), guest));
            token.owner = guest.id;
            table.Apply(new Command("next"), guest);
            Assert.AreEqual(2, world.battle.round);
            table.Apply(new Command("drop",token.id), host);
            Assert.IsNull(world.battle.Current);
        }

        [Test]
        public void SavedTableRestoresNamesOwnersDeckAndPose()
        {
            var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                var files = new Campaigns(folder);
                table.Apply(new Command("owner", token.id, text: guest.id), host);
                table.Apply(new Command("rename", token.id, text: "Катя"), guest);
                table.Apply(new Command("gear", token.id), guest);
                table.Apply(new Command("start"), host);
                files.Write(world, "test");
                var copy = files.Read("test");
                Assert.AreEqual(guest.id, copy.Piece(token.id).owner);
                Assert.AreEqual("Катя", copy.Piece(token.id).Name);
                Assert.IsTrue(copy.Piece(token.id).gear);
                Assert.AreEqual(token.x, copy.Piece(token.id).x);
                Assert.AreEqual(token.id, copy.battle.Current.pieceId);
                CollectionAssert.AreEqual(world.battle.deck, copy.battle.deck);
                File.WriteAllText(Path.Combine(folder, "Tables-v2", "test.json"), "{}");
                Assert.Throws<InvalidMove>(() => files.Read("test"));
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }
    }
}
