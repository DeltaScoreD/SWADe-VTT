using System;
using System.Collections.Generic;

namespace Swade
{
    [Serializable]
    public class Entity
    {
        public string id = Guid.NewGuid().ToString("N");
    }
    [Serializable]
    public class Player : Entity
    {
        public string name;
        public bool host;
    }
    [Serializable]
    public class Piece : Entity
    {
        public string kind = "token", asset, owner = "", text = "";
        public bool gear;
        public string Name => string.IsNullOrEmpty(text) ? asset : text;
        public float x, z, yaw, elevation, pitch, roll, size = 1, alpha = 1, endX, endZ;
        public int layer;
        public bool locked, hidden;
    }
    [Serializable]
    public class Board
    {
        public int width = 20, height = 20, surface;
        public bool grid = true, snap = true;
        public float light = 1;
        public float cellSize = 1;
        public float Width => width * cellSize;
        public float Depth => height * cellSize;

        public float Bound(float x, int length)
        {
            // Отсчёт от края работает и для нечётного количества клеток.
            float edge = length * cellSize / 2;
            float half = cellSize / 2;
            if (snap) x = (float)Math.Floor((x + edge) / cellSize) * cellSize - edge + half;
            return Math.Clamp(x, half - edge, edge - half);
        }
    }
    [Serializable]
    public class Entry : Entity
    {
        public string category, message;
        public bool secret;
    }
    [Serializable]
    public class Slot
    {
        public string pieceId;
        public int card = -1; // Участник добавлен, но карты ещё не раздавали.
        public bool done;
    }
    [Serializable]
    public class Battle
    {
        public List<Slot> slots = new List<Slot>();
        public List<int> deck = new List<int>();
        public int round;
        public int turn = -1;
        public bool jokerDealt;
        public Slot Current => turn >= 0 && turn < slots.Count ? slots[turn] : null;
    }
    [Serializable]
    public class Face
    {
        public int sides, value;
    }
    [Serializable]
    public class Effects
    {
        public string actor;
        public List<Face> dice = new List<Face>();
    }
    [Serializable]
    public class World
    {
        public int version = 2;
        public string title = "Новая кампания";
        public Board board = new Board();
        public Battle battle = new Battle();
        public List<Piece> pieces = new List<Piece>();
        public List<Entry> log = new List<Entry>();
        [NonSerialized] public List<Player> players = new List<Player>();
        [NonSerialized] public Effects fx = new Effects();
        public Piece Piece(string id) => pieces.Find(p => p.id == id);
        public void Log(string category, string message, bool secret = false)
        {
            log.Add(new Entry { category = category, message = message, secret = secret });
            if (log.Count > 200)
                log.RemoveAt(0);
        }
    }
    [Serializable]
    public class Command
    {
        public string op, id, key, text;
        public string[] ids;
        public int[] diceSides;
        public int n;
        public float x, z, u, v, height, angle;
        public Command(string op, string id = "", string key = "", int n = 0, string text = "")
        {
            this.op = op;
            this.id = id;
            this.key = key;
            this.n = n;
            this.text = text;
        }
    }
    public class InvalidMove : Exception
    {
        public InvalidMove(string msg) : base(msg) { }
    }
}
