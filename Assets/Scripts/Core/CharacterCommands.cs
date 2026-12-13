using System;
using System.Linq;
using static Swade.Table;

namespace Swade
{
    public static class CharacterCommands
    {
        public static bool Edit(World s, Character c, Command q, Player a, Func<string, string, bool> asset)
        {
            switch (q.op)
            {
                case "remove":
                    Require(a.host && s.battle.Current == null && s.damage.target != c.id, "Завершите бой перед удалением листа");
                    s.pieces.RemoveAll(p => p.sheet == c.id);
                    s.characters.Remove(c);
                    break;
                case "owner":
                    Require(a.host && (q.text == "" || s.players.Any(p => p.id == q.text)));
                    c.owner = q.text;
                    break;
                case "model":
                    Require(a.host && asset("token", q.text));
                    c.model = q.text;
                    var token = s.Token(c.id);
                    if (token != null)
                        token.asset = q.text;
                    break;
                case "field":
                    switch (q.key)
                    {
                        case "name":
                            Require(q.text.Trim().Length is > 0 and <= 48, "Введите имя");
                            c.name = q.text.Trim();
                            break;
                        case "race":
                            c.race = q.text;
                            break;
                        case "group":
                            Require(a.host);
                            c.group = q.text;
                            break;
                        case "description":
                            c.description = q.text;
                            break;
                        case "edges":
                            c.edges = q.text;
                            break;
                        case "hindrances":
                            c.hindrances = q.text;
                            break;
                        case "powers":
                            c.powers = q.text;
                            break;
                        case "notes":
                            c.notes = q.text;
                            break;
                        case "injuries":
                            Require(a.host);
                            c.injuries = q.text;
                            break;
                        default:
                            throw new InvalidMove("Неизвестное поле");
                    }
                    return true;
                case "stat":
                case "bonus":
                    Require(a.host && (Character.Attributes.Contains(q.key) || Data.SkillAttr.ContainsKey(q.key)));
                    var k = c.Stat(q.key);
                    if (q.op == "bonus")
                    {
                        Require(k != null);
                        k.bonus = Math.Clamp(q.n, -10, 10);
                    }
                    else if (q.n == 0)
                    {
                        Require(!Character.Attributes.Contains(q.key) && !Data.CoreSkills.Contains(q.key));
                        c.skills.Remove(k);
                    }
                    else
                    {
                        Require(q.n >= 4 && q.n <= 12 && q.n % 2 == 0);
                        if (k == null)
                            c.skills.Add(new Skill { name = q.key, die = q.n });
                        else
                            k.die = q.n;
                    }
                    break;
                case "give":
                    Require(a.host && c.bag.Count < 100 && q.text.Trim().Length is > 0 and <= 70);
                    Require(q.key == "item" || q.key == "weapon" && Data.FindWeapon(q.text) != null ||
                        q.n >= 1 && q.n <= 3 && (q.key == "armor" || q.key == "shield"));
                    c.bag.Add(new Item { slot = q.key, name = q.text, rating = q.n });
                    break;
                case "equip":
                case "discard":
                    var i = c.bag.Find(o => o.id == q.key);
                    Require(i != null);
                    if (q.op == "discard")
                    {
                        Require(a.host);
                        c.bag.Remove(i);
                        break;
                    }
                    if (i.worn)
                    {
                        i.worn = false;
                        break;
                    }
                    Require(i.slot != "shield" || !c.Weapon.twoHanded, "Сначала снимите двуручный предмет");
                    foreach (var old in c.bag)
                        if (old.slot == i.slot || old.slot == "shield" && Data.FindWeapon(i.name)?.twoHanded == true)
                            old.worn = false;
                    i.worn = true;
                    break;
                case "adjust":
                    Require(a.host);
                    switch (q.key)
                    {
                        case "wounds":
                            c.wounds = Math.Clamp(c.wounds + q.n, 0, 3);
                            break;
                        case "fatigue":
                            c.fatigue = Math.Clamp(c.fatigue + q.n, 0, 3);
                            if (c.fatigue == 3)
                                c.down = true;
                            break;
                        case "pace":
                            c.pace = Math.Clamp(c.pace + q.n, 1, 100);
                            break;
                        case "bennies":
                            c.bennies = Math.Clamp(c.bennies + q.n, 0, 100);
                            break;
                        case "parry":
                            c.parryMod = Math.Clamp(c.parryMod + q.n, -10, 20);
                            break;
                        case "tough":
                            c.toughMod = Math.Clamp(c.toughMod + q.n, -10, 20);
                            break;
                        case "xp":
                            c.xp = Math.Clamp(c.xp + q.n, 0, 1000);
                            break;
                        case "wild":
                            c.wild = !c.wild;
                            break;
                        case "down":
                            c.down = !c.down;
                            break;
                        case "dead":
                            c.dead = !c.dead;
                            break;
                        case "shaken":
                            c.shaken = !c.shaken;
                            break;
                        case "stunned":
                            c.stunned = !c.stunned;
                            break;
                        case "vulnerable":
                            c.vulnerable = !c.vulnerable;
                            break;
                        case "distracted":
                            c.distracted = !c.distracted;
                            break;
                        default:
                            throw new InvalidMove("Неизвестный показатель");
                    }
                    break;
                default:
                    return false;
            }
            string description = q.op switch
            {
                "remove" => "лист удалён",
                "owner" => "владелец • " + (s.players.Find(p => p.id == q.text)?.name ?? "Ведущий"),
                "model" => "модель • " + q.text,
                "stat" => Data.R(q.key) + (q.n == 0 ? " удалён" : " d" + q.n),
                "bonus" => "поправка " + Data.R(q.key) + " " + q.n,
                "give" => "добавлено • " + q.text,
                "equip" => "экипировка • " + c.bag.Find(i => i.id == q.key)?.name,
                "discard" => "предмет удалён",
                _ => q.key switch
                {
                    "wounds" => "раны " + c.wounds,
                    "fatigue" => "усталость " + c.fatigue,
                    "bennies" => "фишки " + c.bennies,
                    "pace" => "шаг " + c.Pace,
                    "parry" => "защита " + c.Parry,
                    "tough" => "стойкость " + c.Toughness,
                    "xp" => "опыт " + c.xp,
                    "wild" => c.wild ? "Дикая карта" : "Статист",
                    _ => "состояние • " + (c.Status == "" ? "без эффектов" : c.Status)
                }
            };
            s.Log("Стол", a.name + " • " + c.name + " • " + description);
            return true;
        }
    }
}
