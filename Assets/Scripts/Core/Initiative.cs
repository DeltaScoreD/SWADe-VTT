using System;
using System.Linq;
using System.Collections.Generic;
using static Swade.Table;

namespace Swade
{
    public class Initiative
    {
        readonly World s;
        readonly Rolls rolls;
        Battle B => s.battle;
        public Initiative(World state, Rolls rolls)
        {
            s = state;
            this.rolls = rolls;
        }
        // Порядок внутри ранга: трефы, бубны, червы, пики. Файлы отсортированы по масти.
        public static int Image(int card) => card >= 52 ? card : (3 - card % 4) * 13 + card / 4;
        public static string Label(int card) => card >= 52 ? "Джокер" : ("2 3 4 5 6 7 8 9 10 В Д К Т".Split(' ')[card / 4] + " " + new[] { "треф", "бубен", "червей", "пик" }[card % 4]);
        public void Deal()
        {
            Require(string.IsNullOrEmpty(s.damage.target), "Сначала разрешите урон");
            var groups = s.characters.Where(c => !c.down && !c.dead && s.Token(c.id) != null)
                .GroupBy(c => c.wild ? c.id : "group:" + (string.IsNullOrWhiteSpace(c.group) ? c.name : c.group)).ToList();
            Require(groups.Count is > 0 and <= 54, "Разместите на поле от 1 до 54 групп");
            if (B.shuffle || B.deck.Count < groups.Count)
            {
                B.deck = Enumerable.Range(0, 54).ToList();
                for (int i = 53; i > 0; i--)
                {
                    int j = rolls.random.Next(i + 1);
                    (B.deck[i], B.deck[j]) = (B.deck[j], B.deck[i]);
                }
                B.shuffle = false;
                s.Log("Ход", "Колода перемешана");
            }
            foreach (var c in s.characters)
                c.joker = false;
            B.slots.Clear();
            foreach (var group in groups)
            {
                int card = B.deck[0];
                B.deck.RemoveAt(0);
                B.slots.Add(new Slot { card = card, members = group.Select(c => c.id).ToList() });
                if (card >= 52)
                {
                    B.shuffle = true;
                    foreach (var c in group)
                        c.joker = true;
                }
            }
            B.slots.Sort((a, b) => b.card.CompareTo(a.card));
            B.round++;
            s.Log("Ход", "Раунд " + B.round + (B.shuffle ? " • Джокер! Проверьте выдачу фишек" : ""));
            Start(0);
        }
        void Start(int index)
        {
            B.turn = index;
            foreach (string id in B.Current.members)
            {
                var c = s.Hero(id);
                c.moved = 0;
                c.track.Clear();
                c.runBonus = 0;
                c.running = c.defend = false;
                c.actions = 1;
                c.used = 0;
                s.Log("Ход", c.name + " • " + Label(B.Current.card));
                if (c.down || c.dead)
                    continue;
                if (c.stunned)
                {
                    var v = rolls.Trait(c, "Vigor", action: false);
                    if (v.Success)
                    {
                        c.stunned = false;
                        c.vulnerable = v.Raises == 0;
                    }
                    s.Log("Бой", "Оглушение • " + v);
                }
                else if (c.shaken)
                {
                    var v = rolls.Trait(c, "Spirit", action: false);
                    if (v.Success)
                        c.shaken = false;
                    s.Log("Бой", "Выход из шока • " + v);
                }
            }
        }
        public void Execute(Command q, Player a)
        {
            Require(a.host || q.op == "next" && B.Current?.members.Any(id => s.Hero(id).Can(a.id)) == true);
            Require(string.IsNullOrEmpty(s.damage.target), "Сначала разрешите урон");
            if (q.op == "start")
            {
                Deal();
                return;
            }
            if (q.op == "shuffle")
            {
                B.shuffle = true;
                s.Log("Ход", "Перемешать перед следующей раздачей");
                return;
            }
            if (q.op == "end")
            {
                foreach (var c in s.characters)
                {
                    c.joker = c.running = c.defend = false;
                    c.actions = 1;
                    c.aim = c.used = 0;
                    c.moved = 0;
                    c.track.Clear();
                }
                s.battle = new Battle();
                s.Log("Ход", "Бой завершён");
                return;
            }
            Require(B.Current != null);
            if (q.op == "turn")
            {
                Require(q.n >= 0 && q.n < B.slots.Count);
                Start(q.n);
                return;
            }
            foreach (var id in B.Current.members)
            {
                var c = s.Hero(id);
                c.distracted = c.vulnerable = false;
                c.aim = Math.Max(0, c.aim - 1);
            }
            if (B.turn + 1 == B.slots.Count)
                Deal();
            else
                Start(B.turn + 1);
        }
    }
}
