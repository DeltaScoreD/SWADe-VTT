using System;

namespace Swade
{
    public class Table
    {
        public readonly World state;
        readonly Random random;
        readonly Func<string, string, bool> asset;
        public Table(World state, Func<string, string, bool> asset, Random random = null)
        {
            this.state = state;
            this.asset = asset;
            this.random = random ?? new Random();
        }
        public static void Require(bool ok, string msg = "Нет прав на это действие")
        {
            if (!ok)
                throw new InvalidMove(msg);
        }
        public static bool CanEdit(Piece piece, string player, bool host)
        {
            if (piece == null || piece.locked) return false;
            return host || (piece.kind == "token" && !piece.hidden && piece.owner == player && !string.IsNullOrEmpty(player));
        }

        // На ведущем выполняется одна и та же проверка для местной и сетевой команды.
        public void Apply(Command q, Player player)
        {
            Require(q != null && player != null);
            q.text ??= "";
            q.key ??= "";
            Require(q.text.Length <= 1200 && q.key.Length <= 120 && q.n >= -1000 && q.n <= 1000 &&
                Math.Abs(q.x) <= 500 && Math.Abs(q.z) <= 500 && Math.Abs(q.u) <= 500 && Math.Abs(q.v) <= 500,
                "Недопустимые параметры");
            state.fx = new Effects();
            var p = state.Piece(q.id);
            var game = state.battle;
            switch (q.op)
            {
                case "tray":
                    TableDice.Roll(state, player.name, q.diceSides, random);
                    return;
                case "say":
                    Require(!string.IsNullOrWhiteSpace(q.text));
                    state.Log("Стол", player.name + " • " + q.text, player.host && q.n == 1);
                    return;
                case "next":
                    Require(game.Current != null && (player.host || state.Piece(game.Current.pieceId)?.owner == player.id));
                    Require(string.IsNullOrEmpty(q.id) || q.id == game.Current.pieceId, "Ход уже сменился");
                    Initiative.Next(state, random);
                    return;
                case "move":
                case "rotate":
                case "drop":
                case "rename":
                case "gear":
                case "animate":
                    Require(CanEdit(p, player.id, player.host));
                    Edit(p, q);
                    return;
            }

            Require(player.host);
            switch (q.op)
            {
                case "owner":
                    Require(p?.kind == "token" && state.players.Exists(a => a.id == q.text));
                    p.owner = q.text;
                    break;
                case "place":
                    Place(q);
                    break;
                case "pose":
                    Require(p != null && !p.locked && (p.kind == "prop" || p.kind == "map"));
                    Require(Math.Abs(q.height) <= 100 && Math.Abs(q.angle) <= 360);
                    Position(p, q.x, q.z);
                    p.elevation = Math.Clamp(q.height, 0, 50);
                    p.pitch = q.u % 360;
                    p.yaw = q.angle % 360;
                    p.roll = q.v % 360;
                    break;
                case "clearLines":
                    state.pieces.RemoveAll(item => item.kind == "line" && !item.locked);
                    break;
                case "object":
                    Require(p != null);
                    Require(!p.locked || q.key == "lock" || q.key == "hide", "Объект заблокирован");
                    Properties(p, q);
                    break;
                case "board":
                    Settings(state.board, q);
                    break;
                case "joinOrder":
                    Initiative.Add(state, q.ids, random);
                    break;
                case "leaveOrder":
                    Initiative.Remove(state, q.id);
                    break;
                case "start":
                    Initiative.Deal(state, q.ids, random);
                    break;
                case "turn":
                    int index = game.slots.FindIndex(s => s.pieceId == q.id);
                    Require(index >= 0 && game.round > 0, "Сначала раздайте карты");
                    game.turn = index;
                    game.Current.done = false;
                    break;
                case "end":
                    state.battle = new Battle();
                    break;
                default:
                    throw new InvalidMove("Неизвестное действие");
            }
        }

        void Edit(Piece p, Command q)
        {
            switch (q.op)
            {
                case "drop":
                    Initiative.Remove(state, p.id);
                    state.pieces.Remove(p);
                    break;
                case "move":
                    float x = p.x, z = p.z;
                    Position(p, q.x, q.z);
                    if (p.kind == "line")
                    {
                        p.endX += p.x - x;
                        p.endZ += p.z - z;
                    }
                    break;
                case "rotate":
                    if (p.kind == "line")
                    {
                        double angle = q.n * Math.PI / 180;
                        var dx = p.endX - p.x;
                        var dz = p.endZ - p.z;
                        p.endX = p.x + (float)(dx * Math.Cos(angle) + dz * Math.Sin(angle));
                        p.endZ = p.z + (float)(dz * Math.Cos(angle) - dx * Math.Sin(angle));
                    }
                    p.yaw = (p.yaw + q.n) % 360;
                    break;
                case "rename":
                    Require(p.kind == "token" && q.text.Trim().Length is > 0 and <= 36, "Введите имя до 36 символов");
                    p.text = q.text.Trim().Replace("<", "‹");
                    break;
                case "gear":
                    Require(p.kind == "token");
                    p.gear = !p.gear;
                    break;
                case "animate":
                    Require(p.kind == "token");
                    state.fx.actor = p.id;
                    break;
            }
        }

        void Place(Command q)
        {
            Require(state.pieces.Count < 1000, "Достигнут лимит объектов");
            Require(q.key == "note" || q.key == "line" || asset(q.key, q.text), "Ресурс недоступен");
            var b = state.board;
            var p = new Piece
            {
                kind = q.key,
                asset = q.key == "note" ? "" : q.text,
                text = q.key == "note" ? q.text : "",
                yaw = q.key == "token" ? 150 : 0,
                size = q.key == "map" ? b.Width : 1,
                endX = Math.Clamp(q.u, -b.Width * .5f, b.Width * .5f),
                endZ = Math.Clamp(q.v, -b.Depth * .5f, b.Depth * .5f)
            };
            Position(p, q.x, q.z);
            state.pieces.Add(p);
        }

        void Properties(Piece p, Command q)
        {
            switch (q.key)
            {
                case "lock":
                    p.locked = !p.locked;
                    break;
                case "hide":
                    Require(p.kind != "token");
                    p.hidden = !p.hidden;
                    break;
                case "size":
                    p.size = Math.Clamp(p.size + q.n / 100f, .25f, 150);
                    break;
                case "alpha":
                    p.alpha = Math.Clamp(p.alpha + q.n / 100f, .05f, 1);
                    break;
                case "layer":
                    p.layer = Math.Clamp(p.layer + q.n, -20, 20);
                    break;
                case "copy":
                    Require(state.pieces.Count < 1000);
                    var copy = new Piece { kind = p.kind, asset = p.asset, text = p.text, gear = p.gear, yaw = p.yaw, pitch = p.pitch, roll = p.roll, elevation = p.elevation,
                         size = p.size, alpha = p.alpha, layer = p.layer, endX = p.endX + 1, endZ = p.endZ };
                    Position(copy, p.x + 1, p.z);
                    state.pieces.Add(copy);
                    break;
                default:
                    throw new InvalidMove("Неизвестная операция");
            }
        }

        void Settings(Board b, Command q)
        {
            switch (q.key)
            {
                case "title":
                    Require(!string.IsNullOrWhiteSpace(q.text) && q.text.Length <= 60);
                    state.title = q.text;
                    break;
                case "grid":
                    b.grid = !b.grid;
                    break;
                case "snap":
                    b.snap = !b.snap;
                    break;
                case "surface":
                    b.surface = (b.surface + 1) % 3;
                    break;
                case "light":
                    b.light = Math.Clamp(b.light + q.n * .1f, .1f, 3);
                    break;
                case "width":
                    b.width = Math.Clamp(b.width + q.n, 6, 100);
                    break;
                case "height":
                    b.height = Math.Clamp(b.height + q.n, 6, 100);
                    break;
            }
            if (q.key == "width" || q.key == "height" || q.key == "snap")
                foreach (var piece in state.pieces)
                    Position(piece, piece.x, piece.z);
        }

        void Position(Piece p, float x, float z)
        {
            var b = state.board;
            p.x = p.kind != "token" ? Math.Clamp(x, -b.Width / 2f, b.Width / 2f) : b.Bound(x, b.width);
            p.z = p.kind != "token" ? Math.Clamp(z, -b.Depth / 2f, b.Depth / 2f) : b.Bound(z, b.height);
        }
    }
}
