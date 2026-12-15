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
            using var host = new Room(sender, (kind, key) => kind == "token" && key == "Knight");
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
                // Клиент подключается к уже начавшемуся раунду.
                host.Submit(new Command("place", key: "token", text: "Knight"));
                var token = host.State.pieces.Last();
                host.Submit(new Command("joinOrder") { ids = new[] { token.id } });
                host.Submit(new Command("start"));
                client.Start(false, "Игрок", "127.0.0.1", port, new string('a', 32));
                string file = receiver.Image(hash);
                Until(() => File.Exists(file));
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(file));
                Assert.AreNotEqual(client.Self, host.Self);
                Assert.IsFalse(client.State.log.Any(e => e.secret || e.message.Contains("Приватно")));
                Assert.AreEqual(host.State.battle.Current.card, client.State.battle.Current.card);
                Assert.AreEqual(0, client.State.battle.deck.Count);
                host.Submit(new Command("owner", token.id, text: client.Self));
                Until(() => client.State.Piece(token.id).owner == client.Self);
                bool denied = false;
                client.Message += msg => denied |= msg.Contains("прав");
                client.Submit(new Command("end"));
                Until(() => denied);
                client.Submit(new Command("next", token.id));
                Until(() => client.State.battle.round == 2);
                Assert.AreEqual(host.State.battle.Current.card, client.State.battle.Current.card);
                host.Submit(new Command("leaveOrder", token.id));
                Until(() => client.State.battle.slots.Count == 0);
                Assert.IsNotNull(client.State.Piece(token.id));
                host.Submit(new Command("drop", token.id));
                Until(() => client.State.Piece(token.id) == null);
                var map = host.State.pieces.Single();
                host.Submit(new Command("object", map.id, "hide"));
                Until(() => client.State.pieces.Count == 0);
                var time = File.GetLastWriteTimeUtc(file);
                host.Submit(new Command("object", map.id, "hide"));
                Until(() => client.State.pieces.Count == 1);
                Assert.AreEqual(time, File.GetLastWriteTimeUtc(file));
                client.Submit(new Command("tray") { diceSides = new[] { 6, 100, 8 } });
                Until(() => client.State.fx.dice.Count == 3);
                Assert.AreEqual(3, host.State.fx.dice.Count);
                for (int i = 0; i < 3; i++)
                {
                    Assert.AreEqual(host.State.fx.dice[i].sides, client.State.fx.dice[i].sides);
                    Assert.AreEqual(host.State.fx.dice[i].value, client.State.fx.dice[i].value);
                }
                Assert.AreEqual(host.State.log.Last().message, client.State.log.Last().message);
                client.Dispose();
                Until(() => host.State.players.Count == 1);
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

    }
}
