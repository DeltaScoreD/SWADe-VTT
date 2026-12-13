using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Swade
{
    public class Check
    {
        public int total, tn;
        public bool critical;
        public bool Success => !critical && total >= tn;
        public int Raises => Success ? (total - tn) / 4 : 0;
        public string detail;
        public override string ToString() => detail + " = " + total + " / " + tn + " • " + (critical ? "критический провал" : Success ? "успех, подъёмов " + Raises : "провал");
    }
    public class Rolls
    {
        public readonly Random random;
        public List<Face> faces = new List<Face>();
        public Rolls(Random random)
        {
            this.random = random;
        }
        public int Die(int sides, bool ace, out string detail, bool wild = false)
        {
            Table.Require(sides >= 2 && sides <= 1000, "Неверная кость");
            int total = 0, r;
            var parts = new List<int>();
            do
            {
                r = random.Next(1, sides + 1);
                total += r;
                parts.Add(r);
                if (faces.Count < 20)
                    faces.Add(new Face { sides = sides, value = r, wild = wild });
            } while (ace && r == sides && parts.Count < 50);
            detail = (wild ? "дикий " : "") + "d" + sides + "[" + string.Join("+", parts) + "]";
            return total;
        }
        static readonly Regex Term = new Regex(@"([+-]?)(?:([0-9]{0,2})d([0-9]{1,3})(!?)|(str)|([0-9]{1,4}))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        public int Expression(string raw, int strength, bool explode, out string detail)
        {
            string s = (raw ?? "").Replace(" ", "");
            Table.Require(s.Length is > 0 and <= 80, "Введите бросок, например 2d6+1");
            int at = 0, sum = 0, count = 0;
            var terms = new List<string>();
            foreach (Match m in Term.Matches(s))
            {
                var g = m.Groups;
                Table.Require(m.Index == at && (at == 0 || g[1].Length > 0), "Ошибка выражения");
                at += m.Length;
                int sign = g[1].Value == "-" ? -1 : 1;
                string prefix = sign < 0 ? "− " : terms.Count > 0 ? "+ " : "";
                if (g[6].Success)
                {
                    sum += sign * int.Parse(g[6].Value);
                    terms.Add(prefix + g[6].Value);
                    continue;
                }
                int n = g[2].Length == 0 ? 1 : int.Parse(g[2].Value);
                int sides = g[5].Success ? strength : int.Parse(g[3].Value);
                count += n;
                Table.Require(n > 0 && count <= 40 && sides >= 2, "Проверьте кости и выбранного героя (до 40 костей)");
                for (int i = 0; i < n; i++)
                {
                    sum += sign * Die(sides, explode || g[4].Success || g[5].Success, out var d);
                    terms.Add((i == 0 ? prefix : sign < 0 ? "− " : "+ ") + d);
                }
            }
            Table.Require(at == s.Length, "Ошибка выражения");
            detail = string.Join(" ", terms);
            return sum;
        }
        public Check Trait(Character c, string name, int modifier = 0, int tn = 4, bool action = true)
        {
            var k = c.Stat(name);
            int mod = modifier + (k?.bonus ?? -2) + (c.joker ? 2 : 0) - c.wounds - Math.Min(2, c.fatigue) - (c.distracted ? 2 : 0)
                - (action ? 2 * (c.actions - 1) + (c.running ? 2 : 0) : 0);
            int d = Die(k?.die ?? 4, true, out string detail), wild = 0;
            bool crit = d == 1;
            if (c.wild)
            {
                wild = Die(6, true, out var wd, true);
                crit &= wild == 1;
                detail += " • " + wd;
            }
            else if (crit)
            {
                crit = Die(6, false, out var confirm) == 1;
                detail += " • подтверждение " + confirm;
            }
            return new Check { total = Math.Max(d, wild) + mod, tn = tn, critical = crit, detail = detail + " " + mod.ToString("+0;-0;0") };
        }
    }
}
