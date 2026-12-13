using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

namespace Swade.Tests
{
    public class IntegrationTests
    {
        [Test]
        public void EraserPreservesLockedLinesAndObjects()
        {
            var state = new World();
            var host = new Player { host = true };
            var game = new Table(state, (_, __) => true);
            for (int i = 0; i < 2; i++)
                game.Apply(new Command("place", key: "line") { x = .23f, z = .63f, u = 5, v = 7 }, host);
            var first = state.pieces.First();
            Assert.AreEqual(.23f, first.x);
            game.Apply(new Command("object", first.id, "lock"), host);
            game.Apply(new Command("place", key: "prop", text: "column"), host);
            Assert.Throws<InvalidMove>(() => game.Apply(new Command("clearLines"), new Player()));
            Assert.AreEqual(3, state.pieces.Count);
            game.Apply(new Command("clearLines"), host);
            Assert.AreEqual(first, state.pieces.Single(p => p.kind == "line"));
            Assert.AreEqual(2, state.pieces.Count);
        }

        [TestCase("map")]
        [TestCase("prop")]
        public void PoseIsSpatialAndRequiresHost(string kind)
        {
            var state = new World();
            var host = new Player { host = true };
            var game = new Table(state, (_, __) => true);
            game.Apply(new Command("place", key: kind, text: "resource"), host);
            var p = state.pieces.Single();
            var q = new Command("pose", p.id) { x = 1.12f, z = -3.07f, height = 2.39f, u = 52, v = -89, angle = 91 };
            Assert.Throws<InvalidMove>(() => game.Apply(q, new Player()));
            game.Apply(q, host);
            Assert.AreEqual(q.x, p.x);
            Assert.AreEqual(q.z, p.z);
            Assert.AreEqual(q.height, p.elevation);
            Assert.AreEqual(q.angle, p.yaw);
            Assert.AreEqual(q.u, p.pitch);
            Assert.AreEqual(q.v, p.roll);
            game.Apply(new Command("object", p.id, "lock"), host);
            Assert.Throws<InvalidMove>(() => game.Apply(q, host));
        }

        [Test]
        public void RemoteMapIsCachedAndHiddenObjectsDisappear()
        {
            string folder = Path.Combine(Path.GetTempPath(), "SWADE-Network-" + Guid.NewGuid().ToString("N"));
            var sender = new Campaigns(Path.Combine(folder, "a"));
            var receiver = new Campaigns(Path.Combine(folder, "b"));
            using var host = new Room(sender, (_, _) => false);
            using var client = new Room(receiver, (_, _) => false);
            void Until(Func<bool> done)
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                while (!done() && timer.ElapsedMilliseconds < 6000)
                {
                    host.Pump();
                    client.Pump();
                    Thread.Sleep(4);
                }
                Assert.IsTrue(done(), host.Status + " / " + client.Status);
            }
            try
            {
                var probe = new TcpListener(IPAddress.Loopback, 0);
                probe.Start();
                var port = ((IPEndPoint)probe.LocalEndpoint).Port;
                probe.Stop();
                host.Start(true, "Игрок", "127.0.0.1", port, new string('a', 32));
                var bytes = new byte[180000];
                new Random(42).NextBytes(bytes);
                var hash = Campaigns.Hash(bytes);
                sender.Store(hash, bytes);
                host.Submit(new Command("place", key: "map", text: hash));
                host.Submit(new Command("say", text: "Приватно", n: 1));
                client.Start(false, "Игрок", "127.0.0.1", port, new string('a', 32));
                string file = receiver.Image(hash);
                Until(() => File.Exists(file));
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(file));
                Assert.AreNotEqual(client.Self, host.Self);
                Assert.IsFalse(client.State.log.Any(e => e.secret || e.message.Contains("Приватно")));
                var map = host.State.pieces.Single();
                host.Submit(new Command("object", map.id, "hide"));
                Until(() => client.State.pieces.Count == 0);
                var time = File.GetLastWriteTimeUtc(file);
                host.Submit(new Command("object", map.id, "hide"));
                Until(() => client.State.pieces.Count == 1);
                Assert.AreEqual(time, File.GetLastWriteTimeUtc(file));
                client.Dispose();
                Until(() => host.State.players.Count == 1);
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

        [Test]
        public void MovementIsIndependentOfSheetAndDeletion()
        {
            var s = new World();
            var host = new Player { host = true };
            var table = new Table(s, (_, __) => true);
            table.Apply(new Command("create", key: "Knight", text: "Рыцарь", n: 1), host);
            var hero = s.characters.Single();
            var place = new Command("place", hero.id, "token", text: "Knight");
            table.Apply(place, host);
            Assert.Throws<InvalidMove>(() => table.Apply(place, host));
            var id = s.pieces.Single().id;
            table.Apply(new Command("move", id) { x = 100, z = -50 }, host);
            Assert.AreEqual(9.5f, s.Piece(id).x);
            Assert.AreEqual(-9.5f, s.Piece(id).z);
            table.Apply(new Command("drop", id), host);
            Assert.IsEmpty(s.pieces);
            Assert.AreSame(hero, s.Hero(hero.id));
        }

        [Test]
        public void MovementPathAccumulatesAndResets()
        {
            var state = new World();
            var hero = new Character { name = "Нина" };
            state.characters.Add(hero);
            var token = new Piece { sheet = hero.id, x = .5f, z = .5f };
            state.pieces.Add(token);
            var host = new Player { host = true };
            var game = new Table(state, (_, _) => true);
            game.Apply(new Command("start"), host);
            game.Apply(new Command("move", token.id) { x = 3, z = 4 }, host);
            game.Apply(new Command("move", token.id) { x = 3, z = 6 }, host);
            Assert.AreEqual(7f, hero.moved, .001f);
            Assert.AreEqual(6, hero.track.Count);
            game.Apply(new Command("next"), host);
            Assert.AreEqual(0, hero.moved);
            Assert.IsEmpty(hero.track);
        }

        [TestCase("Меч длинный", 1, true)]
        [TestCase("Меч длинный", 6, false)]
        [TestCase("Лук", 16, true)]
        [TestCase("Лук", 70, false)]
        public void AttackDistance(string item, int distance, bool valid)
        {
            var s = new World();
            var host = new Player { host = true };
            var table = new Table(s, (_, __) => true, new Random(7));
            var c = new Character { name = "Герой" };
            var t = new Character { name = "Соперник" };
            s.characters.AddRange(new[] { c, t });
            s.pieces.Add(new Piece { sheet = c.id });
            s.pieces.Add(new Piece { sheet = t.id, x = distance });
            c.bag.Add(new Item { name = item, slot = "weapon", worn = true });
            var q = new Command("attack", c.id, n: 12, target: t.id);
            if (valid)
            {
                table.Apply(q, host);
                Assert.IsTrue(s.fx.hit);
                Assert.IsNotEmpty(s.fx.dice);
                Assert.IsTrue(s.log.Any(e => e.message.Contains("Урон")));
            }
            else
            {
                Assert.Throws<InvalidMove>(() => table.Apply(q, host));
                Assert.IsEmpty(s.fx.dice);
            }
        }
    }
}
