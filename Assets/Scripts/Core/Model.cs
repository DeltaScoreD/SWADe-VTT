using System;
using System.Collections.Generic;
using System.Linq;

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
        public string name; public bool host;
    }
    [Serializable]
    public class Skill
    {
        public string name; public int die, bonus;
    }
    [Serializable]
    public class Item : Entity
    {
        public string name, slot; public int rating; public bool worn;
    }

    [Serializable]
    public class Character : Entity
    {
        public static readonly string[] Attributes = { "Agility", "Smarts", "Spirit", "Strength", "Vigor" };
        public string name, owner = "", model = "Knight", race = "", description = "", edges = "", hindrances = "", powers = "", notes = "", injuries = "", group = "";
        public bool wild = true, shaken, stunned, vulnerable, distracted, down, dead, running, defend, joker;
        public int wounds, fatigue, bennies = 3, pace = 6, xp, parryMod, toughMod, aim, actions = 1, used;
        public float moved;
        public List<float> track = new List<float>();
        public int runBonus;
        public List<Skill> skills = new List<Skill>();
        public List<Item> bag = new List<Item>();
        public Character()
        {
            foreach (var n in Attributes.Concat(Data.CoreSkills))
                skills.Add(new Skill { name = n, die = 4 });
        }
        public Skill Stat(string n) => skills.Find(v => v.name == n);
        public int Die(string n) => Stat(n)?.die ?? 0;
        public Item Equipped(string slot) => bag.Find(i => i.slot == slot && i.worn);
        public Weapon Weapon => Data.FindWeapon(Equipped("weapon")?.name) ?? Data.Weapons[0];
        public int Armor => Equipped("armor")?.rating ?? 0;
        public int Shield => Equipped("shield")?.rating ?? 0;
        public int Parry => 2 + Die("Fighting") / 2 + Shield + Weapon.parry + parryMod + (defend ? 4 : 0);
        public int Toughness => 2 + Die("Vigor") / 2 + Armor + toughMod;
        public int Pace => Math.Max(1, pace - wounds) + runBonus;
        public int AttributePoints => Attributes.Sum(n => (Die(n) - 4) / 2);
        public int SkillPoints => skills.Where(k => Data.SkillAttr.ContainsKey(k.name)).Sum(k =>
            (k.die - 2) / 2 + Math.Max(0, (k.die - Die(Data.SkillAttr[k.name])) / 2) - (Data.CoreSkills.Contains(k.name) ? 1 : 0));
        public bool Can(string actor) => !string.IsNullOrEmpty(actor) && actor == owner;
        public string Status => (dead ? "† " : down ? "Выбыл " : "") + (shaken ? "Шок " : "") + (stunned ? "Оглушён " : "") +
            (vulnerable ? "Уязвим " : "") + (distracted ? "Отвлечён " : "") + (wounds > 0 ? "Раны " + wounds : "");
    }
    [Serializable]
    public class Piece : Entity
    {
        public string kind = "token", asset, sheet = "", text = "";
        public float x, z, yaw, elevation, pitch, roll, size = 1, alpha = 1, endX, endZ;
        public int layer;
        public bool locked, hidden;
        public double Distance(Piece other) => Math.Sqrt(Math.Pow(x - other.x, 2) + Math.Pow(z - other.z, 2));
    }
    [Serializable]
    public class Board
    {
        public int width = 20, height = 20, surface;
        public bool grid = true, snap = true;
        public float light = 1;
        public float Bound(float x, int length) => Math.Clamp(snap ? (float)Math.Floor(x) + .5f : x, .5f - length / 2f, length / 2f - .5f);
    }
    [Serializable]
    public class Entry : Entity
    {
        public string category, message; public bool secret;
    }
    [Serializable]
    public class Slot
    {
        public List<string> members = new List<string>(); public int card;
    }
    [Serializable]
    public class Battle
    {
        public List<Slot> slots = new List<Slot>();
        public List<int> deck = new List<int>();
        public bool shuffle;
        public int round, turn;
        public Slot Current => turn >= 0 && turn < slots.Count ? slots[turn] : null;
    }
    [Serializable]
    public class Pending
    {
        public string target; public int wounds, soaked; public bool critical;
    }
    [Serializable]
    public class Face
    {
        public int sides, value; public bool wild;
    }
    [Serializable]
    public class Effects
    {
        public string actor, target, clip; public bool hit;
        public List<Face> dice = new List<Face>();
    }
    [Serializable]
    public class World
    {
        public int version = 1;
        public string title = "Новая кампания";
        public Board board = new Board();
        public Battle battle = new Battle();
        public Pending damage = new Pending();
        public List<Character> characters = new List<Character>();
        public List<Piece> pieces = new List<Piece>();
        public List<Entry> log = new List<Entry>();
        [NonSerialized] public List<Player> players = new List<Player>();
        [NonSerialized] public Effects fx = new Effects();
        public Character Hero(string id) => characters.Find(c => c.id == id);
        public Piece Piece(string id) => pieces.Find(p => p.id == id);
        public Piece Token(string id) => pieces.Find(p => p.sheet == id);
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
        public string op, id, key, text, target;
        public int n, tn;
        public float x, z, u, v, height, angle;
        public Command(string op, string id = "", string key = "", int n = 0, string text = "", string target = "", int tn = 4)
        {
            this.op = op;
            this.id = id;
            this.key = key;
            this.n = n;
            this.text = text;
            this.target = target;
            this.tn = tn;
        }
    }
    public class InvalidMove : Exception
    {
        public InvalidMove(string msg) : base(msg) { }
    }
}
