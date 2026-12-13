using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using Peer = Swade.Transport.Peer;

namespace Swade
{
    public sealed class Room : IDisposable
    {
        readonly Transport wire = new();
        readonly List<Peer> clients = new();
        readonly Diff local = new(), network = new();
        readonly HashSet<string> requested = new();
        readonly Func<string, string, bool> models;
        public readonly Campaigns files;
        Peer server;
        Table table;
        public World State { get; private set; } = new();
        public string Self
        {
            get; private set;
        }
        public bool Host
        {
            get; private set;
        }
        public string Status { get; private set; } = "Подключение…";
        public event Action<Changes> Changed;
        public event Action<string> Message;
        public Room(Campaigns files, Func<string, string, bool> models)
        {
            this.files = files;
            this.models = models;
        }
        bool Asset(string kind, string key) => kind == "map" ? Campaigns.IsKey(key) && File.Exists(files.Image(key)) : models(kind, key);
        public void Start(bool host, string name, string ip, int port, string secret)
        {
            Host = host;
            if (!host)
            {
                wire.Join(ip, port, JsonUtility.ToJson(new Command("hello", text: name, key: secret)));
                return;
            }
            Self = Campaigns.Hash("host:" + secret);
            State.players.Add(new Player { name = name, id = Self, host = true });
            try
            {
                wire.Listen(port);
                Status = "Ведущий • " + port;
            }
            catch (Exception e) { Status = "Локально • " + e.Message; }
            State.Log("Стол", name + " открыл стол");
            Load(State);
        }
        public void Load(World next)
        {
            Table.Require(Host && next.pieces.All(p => p.kind is "line" or "note" || Asset(p.kind, p.asset)), "Не найден ресурс");
            next.players = State.players;
            State = next;
            table = new Table(State, Asset);
            Publish(true);
        }
        void Publish(bool reset = false)
        {
            var delta = network.Take(State, false, reset);
            if (clients.Count > 0)
            {
                var payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(delta));
                foreach (var p in clients)
                    p.Send(payload);
            }
            Changed?.Invoke(local.Take(State, true, reset));
        }
        public void Submit(Command q)
        {
            try
            {
                if (Host)
                {
                    table.Apply(q, State.players[0]);
                    Publish();
                }
                else if (server != null && Self != null)
                    server.Send(JsonUtility.ToJson(q));
                else
                    Message?.Invoke("Нет соединения");
            }
            catch (InvalidMove e) { Message?.Invoke(e.Message); }
        }
        public void Pump()
        {
            if (wire.error != null)
            {
                Status = "Ошибка • " + wire.error;
                wire.error = null;
                Message?.Invoke(Status);
            }
            wire.Pump((p, bytes) =>
            {
                try
                {
                    if (Host)
                        FromClient(p, bytes);
                    else
                        FromServer(p, bytes);
                }
                catch (InvalidMove e)
                {
                    if (Host)
                        p.Send(JsonUtility.ToJson(new Changes { notice = e.Message }));
                    else
                        Message?.Invoke(e.Message);
                }
                catch (Exception e) { Debug.LogWarning(e); p.Dispose(); }
            });
        }
        void FromClient(Peer p, byte[] bytes)
        {
            if (bytes == null)
            {
                if (clients.Remove(p))
                {
                    State.players.Remove(p.player);
                    State.Log("Стол", p.player.name + " вышел");
                    State.fx = new();
                    Publish();
                }
                return;
            }
            var q = JsonUtility.FromJson<Command>(Encoding.UTF8.GetString(bytes));
            if (p.player == null)
            {
                if (q?.op != "hello" || q.key?.Length != 32 || string.IsNullOrWhiteSpace(q.text) || q.text.Length > 64)
                {
                    p.Dispose();
                    return;
                }
                var id = Campaigns.Hash(q.key);
                if (State.players.Any(a => a.id == id))
                {
                    p.Dispose();
                    return;
                }
                p.player = new Player { name = q.text, id = id };
                State.players.Add(p.player);
                State.fx = new();
                State.Log("Стол", q.text + " подключился");
                Publish();
                var snapshot = new Diff().Take(State, false, true);
                snapshot.self = id;
                p.Send(JsonUtility.ToJson(snapshot));
                clients.Add(p);
                return;
            }
            if (q.op == "image")
            {
                Table.Require(Campaigns.IsKey(q.key) && State.pieces.Any(m => m.kind == "map" && !m.hidden && m.asset == q.key));
                var data = File.ReadAllBytes(files.Image(q.key));
                byte[] packet = new byte[data.Length + 65];
                Encoding.ASCII.GetBytes(q.key, 0, 64, packet, 1);
                Buffer.BlockCopy(data, 0, packet, 65, data.Length);
                p.Send(packet);
                return;
            }
            table.Apply(q, p.player);
            Publish();
        }
        void FromServer(Peer p, byte[] bytes)
        {
            if (bytes == null)
            {
                server = null;
                Self = null;
                Status = "Связь потеряна";
                Message?.Invoke(Status);
                return;
            }
            if (bytes.Length == 0)
            {
                server = p;
                return;
            }
            if (bytes[0] == 0)
            {
                string key = Encoding.ASCII.GetString(bytes, 1, 64);
                if (!requested.Remove(key))
                    return;
                byte[] data = new byte[bytes.Length - 65];
                Buffer.BlockCopy(bytes, 65, data, 0, data.Length);
                files.Store(key, data);
                Changed?.Invoke(new Changes { pieces = State.pieces.FindAll(x => x.asset == key) });
                return;
            }
            var change = JsonUtility.FromJson<Changes>(Encoding.UTF8.GetString(bytes));
            if (!string.IsNullOrEmpty(change.notice))
            {
                Message?.Invoke(change.notice);
                return;
            }
            if (!string.IsNullOrEmpty(change.self))
                Self = change.self;
            if (change.reset)
                State = new World();
            change.Apply(State);
            Status = "В сети";
            foreach (var item in change.pieces)
                if (item.kind == "map" && !File.Exists(files.Image(item.asset)) && requested.Add(item.asset))
                    p.Send(JsonUtility.ToJson(new Command("image", key: item.asset)));
            Changed?.Invoke(change);
        }
        public void Dispose() => wire.Dispose();
    }
}
