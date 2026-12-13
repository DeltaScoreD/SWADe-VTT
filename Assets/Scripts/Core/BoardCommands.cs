using System;
using System.Linq;

namespace Swade
{
    public class Table
    {
        public readonly World state;
        public readonly Rolls rolls;
        readonly Func<string, string, bool> asset;
        readonly Combat combat;
        public Table(World state, Func<string, string, bool> asset, Random random = null)
        {
            this.state = state;
            this.asset = asset;
            rolls = new Rolls(random ?? new Random());
            combat = new Combat(state, rolls);
        }
        public static void Require(bool ok, string msg = "Нет прав на это действие")
        {
            if (!ok)
                throw new InvalidMove(msg);
        }
        public bool CanEdit(Piece p, Player a) => p != null && (a.host || (!p.hidden && !p.locked && state.Hero(p.sheet)?.Can(a.id) == true));
        public void Apply(Command q, Player a)
        {
            Require(q != null && q.op != null && a != null);
            Require((q.text?.Length ?? 0) <= 1200 && (q.key?.Length ?? 0) <= 120 && (q.id?.Length ?? 0) <= 64 &&
                (q.target?.Length ?? 0) <= 64 && q.n >= -1000 && q.n <= 1000 &&
                Math.Abs(q.x) <= 500 && Math.Abs(q.z) <= 500 && Math.Abs(q.u) <= 500 && Math.Abs(q.v) <= 500, "Недопустимые параметры");
            q.text ??= "";
            q.key ??= "";
            q.target ??= "";
            state.fx = new Effects();
            rolls.faces = state.fx.dice;
            var c = state.Hero(q.id);
            var p = state.Piece(q.id);
            var b = state.board;
            switch (q.op)
            {
                case "place":
                    Require(a.host || (q.key == "token" && c?.Can(a.id) == true));
                    Require(state.pieces.Count < 1000, "Достигнут лимит объектов");
                    Require(q.key == "note" || q.key == "line" || asset(q.key, q.text), "Ресурс недоступен");
                    if (c != null)
                        Require(q.key == "token" && state.Token(c.id) == null && c.model == q.text, "Персонаж уже на поле или модель изменилась");
                    p = new Piece
                    {
                        kind = q.key,
                        asset = q.key == "note" ? "" : q.text,
                        sheet = c?.id ?? "",
                        text = q.key == "note" ? q.text : "",
                        yaw = q.key == "token" ? 150 : 0,
                        size = q.key == "map" ? b.width : 1,
                        endX = Math.Clamp(q.u, -b.width * .5f, b.width * .5f),
                        endZ = Math.Clamp(q.v, -b.height * .5f, b.height * .5f)
                    };
                    Position(p, q.x, q.z);
                    state.pieces.Add(p);
                    return;
                case "pose":
                    Require(a.host && p != null && !p.locked && (p.kind == "prop" || p.kind == "map"));
                    Require(Math.Abs(q.height) <= 100 && Math.Abs(q.angle) <= 360);
                    Position(p, q.x, q.z);
                    p.elevation = Math.Clamp(q.height, 0, 50);
                    p.pitch = q.u % 360;
                    p.yaw = q.angle % 360;
                    p.roll = q.v % 360;
                    return;
                case "clearLines":
                    Require(a.host);
                    state.pieces.RemoveAll(item => item.kind == "line" && !item.locked);
                    return;
                case "move":
                case "rotate":
                case "drop":
                    Require(CanEdit(p, a) && !p.locked);
                    if (q.op == "drop")
                    {
                        state.Hero(p.sheet)?.track.Clear();
                        state.pieces.Remove(p);
                        return;
                    }
                    if (q.op == "rotate")
                    {
                        if (p.kind == "line")
                        {
                            double angle = q.n * Math.PI / 180;
                            var dx = p.endX - p.x;
                            var dz = p.endZ - p.z;
                            p.endX = p.x + (float)(dx * Math.Cos(angle) + dz * Math.Sin(angle));
                            p.endZ = p.z + (float)(dz * Math.Cos(angle) - dx * Math.Sin(angle));
                        }
                        p.yaw = (p.yaw + q.n) % 360;
                        return;
                    }
                    float x = p.x, z = p.z;
                    Position(p, q.x, q.z);
                    if (p.kind == "line")
                    {
                        p.endX += p.x - x;
                        p.endZ += p.z - z;
                    }
                    var hero = state.Hero(p.sheet);
                    if (hero != null && state.battle.Current != null)
                    {
                        if (hero.track.Count == 0)
                        {
                            hero.track.Add(x);
                            hero.track.Add(z);
                        }
                        if (hero.track.Count >= 256)
                            hero.track.RemoveRange(0, 2);
                        hero.track.Add(p.x);
                        hero.track.Add(p.z);
                        hero.moved += (float)Math.Sqrt(Math.Pow(p.x - x, 2) + Math.Pow(p.z - z, 2));
                        state.Log("Ход", $"{hero.name} прошёл {hero.moved:0.#} из {hero.Pace}" + (hero.moved > hero.Pace ? " • проверьте движение" : ""));
                    }
                    return;
                case "object":
                    Require(a.host && p != null);
                    Require(!p.locked || q.key == "lock" || q.key == "hide", "Объект заблокирован");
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
                            var copy = new Piece { kind = p.kind, asset = p.asset, text = p.text, yaw = p.yaw, pitch = p.pitch, roll = p.roll, elevation = p.elevation, size = p.size, alpha = p.alpha, layer = p.layer, endX = p.endX + 1, endZ = p.endZ };
                            Position(copy, p.x + 1, p.z);
                            state.pieces.Add(copy);
                            break;
                        default:
                            throw new InvalidMove("Неизвестная операция");
                    }
                    return;
                case "board":
                    Require(a.host);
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
                    if (q.key == "width" || q.key == "height")
                        foreach (var piece in state.pieces)
                            Position(piece, piece.x, piece.z);
                    return;
                case "create":
                    Require(a.host && asset("token", q.key) && state.characters.Count < 500);
                    Require(q.text.Trim().Length is > 0 and <= 48, "Введите имя до 48 символов");
                    Require(string.IsNullOrEmpty(q.id) || (p != null && p.kind == "token" && !p.locked && p.sheet == "" && p.asset == q.key));
                    c = new Character { name = q.text.Trim(), model = q.key, wild = q.n == 1, bennies = q.n == 1 ? 3 : 0 };
                    state.characters.Add(c);
                    if (p != null)
                        p.sheet = c.id;
                    state.Log("Стол", "Новый персонаж • " + c.name);
                    return;
                case "say":
                    Require(!string.IsNullOrWhiteSpace(q.text));
                    state.Log("Стол", a.name + " • " + q.text, a.host && q.n == 1);
                    return;
                case "dice":
                case "start":
                case "end":
                case "next":
                case "turn":
                case "shuffle":
                    combat.Execute(q, a, c);
                    return;
            }
            Require(c != null && (a.host || c.Can(a.id)));
            if (!a.host)
                Require(q.op is "accept" or "soak" || state.Token(c.id)?.locked != true, "Персонаж заблокирован");
            if (CharacterCommands.Edit(state, c, q, a, asset))
                return;
            combat.Execute(q, a, c);
        }
        void Position(Piece p, float x, float z)
        {
            var b = state.board;
            p.x = p.kind != "token" ? Math.Clamp(x, -b.width / 2f, b.width / 2f) : b.Bound(x, b.width);
            p.z = p.kind != "token" ? Math.Clamp(z, -b.height / 2f, b.height / 2f) : b.Bound(z, b.height);
        }
    }
}
