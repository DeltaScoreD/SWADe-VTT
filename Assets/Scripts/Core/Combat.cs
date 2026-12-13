using System;
using System.Linq;
using System.Collections.Generic;
using static Swade.Table;

namespace Swade
{
    public class Combat
    {
        readonly World s;
        readonly Rolls dice;
        readonly Initiative initiative;
        readonly Dictionary<string, (Command command, int total)> previous = new Dictionary<string, (Command, int)>();
        public Combat(World world, Rolls dice)
        {
            s = world;
            this.dice = dice;
            initiative = new Initiative(s, dice);
        }
        void Log(string message) => s.Log("Бой", message);
        public void Execute(Command q, Player a, Character c)
        {
            if (q.op == "dice")
            {
                int total = dice.Expression(q.text, c?.Die("Strength") ?? 0, q.n == 1, out var detail);
                s.Log("Кости", a.name + " • " + detail + " = " + total);
                return;
            }
            if (q.op is "start" or "next" or "turn" or "end" or "shuffle")
            {
                initiative.Execute(q, a);
                return;
            }
            Require(c != null && (a.host || c.Can(a.id)));
            var t = s.Hero(q.target);
            Require(q.n >= -50 && q.n <= 50);
            switch (q.op)
            {
                case "trait":
                    Check(c, q);
                    return;
                case "reroll":
                    Require(previous.TryGetValue(c.id, out var last), "Нет доступной проверки");
                    Spend(c);
                    Check(c, last.command, last.total);
                    return;
                case "unshake":
                    Require(c.shaken);
                    Spend(c);
                    c.shaken = false;
                    Log(c.name + " выходит из шока");
                    return;
                case "soak":
                case "accept":
                    var p = s.damage;
                    Require(p.target == c.id);
                    if (q.op == "soak")
                    {
                        Require(!p.critical);
                        Spend(c);
                        var v = dice.Trait(c, "Vigor", action: false);
                        p.critical = v.critical;
                        p.soaked = v.critical ? 0 : Math.Max(p.soaked, v.Success ? 1 + v.Raises : 0);
                        Log(c.name + " • поглощение " + v + " • снято " + p.soaked);
                        if (p.soaked < p.wounds)
                            return;
                    }
                    Wound(c, Math.Max(0, p.wounds - p.soaked));
                    s.damage = new Pending();
                    return;
                case "damage":
                    Require(a.host && q.n >= 0);
                    Damage(c, q.n, 0);
                    return;
                case "actions":
                    Require(q.n is >= 1 and <= 3 && (a.host || c.used == 0));
                    c.actions = q.n;
                    Log(c.name + " • действий " + q.n);
                    return;
            }
            Require(a.host || s.battle.Current == null || s.battle.Current.members.Contains(c.id), "Сейчас чужой ход");
            Require(!c.down && !c.dead && !c.shaken && !c.stunned, "Проверьте состояния персонажа");
            if (q.op == "run")
            {
                Require(!c.running);
                c.running = true;
                int pace = dice.Die(6, false, out string d);
                c.runBonus = pace;
                Log(c.name + " • бег " + d + " • доступно " + c.Pace);
                return;
            }
            Require(a.host || s.battle.Current == null || c.used < c.actions, "Заявленные действия исчерпаны");
            switch (q.op)
            {
                case "attack":
                    Attack(c, t, q.n);
                    break;
                case "aim":
                    c.aim = 2;
                    Log(c.name + " целится");
                    break;
                case "defend":
                    c.defend = true;
                    Effect(c, "Block");
                    Log(c.name + " • оборона, защита " + c.Parry);
                    break;
                case "heal":
                    Require(t != null && !t.dead && t.wounds > 0, "Выберите раненого");
                    var h = dice.Trait(c, "Healing", q.n);
                    if (h.critical)
                        Wound(t, 1);
                    else if (h.Success)
                        t.wounds = Math.Max(0, t.wounds - (h.Raises > 0 ? 2 : 1));
                    Log(c.name + " • лечение " + t.name + " • " + h + " • осталось ран " + t.wounds);
                    break;
                case "test":
                    Require(t != null && t != c && Data.SkillAttr.ContainsKey(q.key));
                    var r = dice.Trait(c, q.key, q.n);
                    var resistance = dice.Trait(t, Data.SkillAttr[q.key], action: false);
                    bool won = r.Success && (resistance.critical || r.total > resistance.total);
                    if (won)
                    {
                        if (q.text == "vulnerable")
                            t.vulnerable = true;
                        else
                            t.distracted = true;
                        if (r.total >= Math.Max(4, resistance.total) + 4)
                            t.shaken = true;
                    }
                    Log(c.name + " • " + r + " против " + t.name + " • " + resistance + " • " + (won ? t.Status : "без эффекта"));
                    break;
                default:
                    throw new InvalidMove("Неизвестное действие");
            }
            if (s.battle.Current != null)
                c.used++;
        }
        void Check(Character c, Command q, int floor = int.MinValue)
        {
            Require(q.tn >= 1 && q.tn <= 100 && (Character.Attributes.Contains(q.key) || Data.SkillAttr.ContainsKey(q.key)));
            var r = dice.Trait(c, q.key, q.n, q.tn);
            if (!r.critical && r.total < floor)
            {
                r.detail += " • сохранён результат";
                r.total = floor;
            }
            previous.Remove(c.id);
            if (!r.critical)
                previous[c.id] = (q, r.total);
            s.Log("Кости", c.name + " • " + Data.R(q.key) + " • " + r);
            if (q.key == "Spellcasting")
                Effect(c, "Spellcast_Shoot");
        }
        void Spend(Character c)
        {
            Require(c.bennies > 0, "Нет фишек");
            c.bennies--;
            Log(c.name + " тратит фишку");
        }
        void Effect(Character c, string clip)
        {
            s.fx.actor = c.id;
            s.fx.clip = clip;
        }
        void Attack(Character c, Character t, int mod)
        {
            Require(string.IsNullOrEmpty(s.damage.target), "Сначала разрешите урон");
            var source = s.Token(c.id);
            var goal = t == null ? null : s.Token(t.id);
            Require(t != null && c != t && !t.dead && source != null && goal != null, "Нужна цель на поле");
            var w = c.Weapon;
            double range = source.Distance(goal);
            Require(range <= (w.Melee ? 1.5 + w.reach : w.r3), "Вне дистанции");
            int band = w.Melee || range <= w.r1 ? 0 : range <= w.r2 ? 1 : 2;
            int tn = w.Melee ? t.Parry : 4;
            int gang = 0;
            if (w.Melee)
            {
                foreach (var other in s.characters)
                {
                    if (other == c || other == t || other.dead || other.down || other.stunned || other.shaken)
                        continue;
                    var pos = s.Token(other.id);
                    if (pos == null || pos.Distance(goal) > 1.5)
                        continue;
                    gang += string.IsNullOrEmpty(other.owner) == string.IsNullOrEmpty(c.owner) ? 1 : -1;
                }
                mod += Math.Clamp(gang, 0, 4);
            }
            else
            {
                mod -= 2 * band;
                if (c.aim > 0)
                {
                    mod += Math.Max(2, 2 * band);
                    c.aim = 0;
                }
                if (w.shotgun)
                    mod += 2;
            }
            if (t.vulnerable || t.stunned)
                mod += 2;
            var r = dice.Trait(c, w.skill, mod, tn);
            Log($"{c.name} → {t.name} • {w.name} • {range:0.#} кл. • {r}");
            Effect(c, w.Melee ? (w.twoHanded ? "2H_Melee_Attack_Chop" : "1H_Melee_Attack_Chop") : w.skill == "Athletics" ? "Throw" : "2H_Ranged_Shoot");
            s.fx.target = t.id;
            s.fx.hit = r.Success;
            if (!r.Success)
                return;
            string expr = (w.shotgun ? (3 - band) + "d6" : w.dmg) + (r.Raises > 0 ? "+d6" : "") + (c.joker ? "+2" : "");
            int dmg = dice.Expression(expr, c.Die("Strength"), true, out var detail);
            Log("Урон • " + detail + " = " + dmg + " • ББ " + w.ap);
            Damage(t, dmg, w.ap);
        }
        public void Damage(Character t, int amount, int ap)
        {
            Require(string.IsNullOrEmpty(s.damage.target), "Сначала разрешите урон");
            int threshold = t.Toughness - Math.Min(ap, t.Armor);
            int margin = amount - threshold;
            Log(t.name + " • урон " + amount + " против " + threshold);
            if (margin < 0)
                return;
            int count = margin / 4;
            if (count == 0 && !t.shaken)
            {
                t.shaken = true;
                Log(t.name + " • шок");
                return;
            }
            count = Math.Max(1, count);
            if (t.bennies > 0)
            {
                s.damage = new Pending { target = t.id, wounds = count };
                Log("Ожидается поглощение • ран " + count);
                return;
            }
            Wound(t, count);
        }
        void Wound(Character t, int n)
        {
            t.shaken = n > 0;
            if (t.wounds + n > (t.wild ? 3 : 0))
                t.down = true;
            t.wounds = Math.Min(3, t.wounds + n);
            Log(t.name + " • ран получено " + n + " • " + t.Status);
        }
    }
}
