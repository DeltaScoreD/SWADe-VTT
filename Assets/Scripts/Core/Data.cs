using System.Collections.Generic;

namespace Swade
{
    public class Weapon
    {
        public string name, dmg, skill; public int rof = 1, r1, r2, r3, reach, parry, ap; public bool twoHanded, shotgun;
        public bool Melee
        {
            get
            {
                return r1 == 0;
            }
        }
    }

    /// <summary>Справочники по правилам: навыки и связанные параметры, русские названия, оружие.</summary>
    public static class Data
    {
        /// <summary>Навыки по русскому алфавиту, как в книге. Ключи - внутренние английские имена.</summary>
        public static readonly string[] SkillList = { "Gambling", "Academics", "Athletics", "Weird Science", "Faith", "Riding", "Notice", "Battle", "Driving", "Thievery", "Survival", "Performance",
            "Fighting", "Intimidation", "Spellcasting", "Healing", "Taunt", "Science", "Occult", "Common Knowledge", "Piloting", "Research", "Psionics", "Repair", "Stealth", "Shooting",
            "Boating", "Focus", "Persuasion", "Hacking", "Electronics", "Language" };
        public static readonly string[] CoreSkills = { "Athletics", "Notice", "Common Knowledge", "Stealth", "Persuasion" };
        public static readonly Dictionary<string, string> SkillAttr = new Dictionary<string, string> {
            {"Athletics","Agility"},{"Common Knowledge","Smarts"},{"Notice","Smarts"},{"Persuasion","Spirit"},{"Stealth","Agility"},{"Fighting","Agility"},{"Shooting","Agility"},
            {"Healing","Smarts"},{"Intimidation","Spirit"},{"Taunt","Smarts"},{"Riding","Agility"},{"Survival","Smarts"},{"Thievery","Agility"},{"Repair","Smarts"},
            {"Research","Smarts"},{"Occult","Smarts"},{"Academics","Smarts"},{"Battle","Smarts"},{"Driving","Agility"},{"Boating","Agility"},{"Piloting","Agility"},
            {"Language","Smarts"},{"Gambling","Smarts"},{"Performance","Spirit"},{"Science","Smarts"},{"Electronics","Smarts"},{"Spellcasting","Smarts"},{"Faith","Spirit"},
            {"Focus","Spirit"},{"Psionics","Smarts"},{"Weird Science","Smarts"},{"Hacking","Smarts"} };
        static readonly Dictionary<string, string> ru = new Dictionary<string, string> {
            {"Agility","Ловкость"},{"Smarts","Смекалка"},{"Spirit","Характер"},{"Strength","Сила"},{"Vigor","Выносливость"},
            {"Athletics","Атлетика"},{"Common Knowledge","Осведомлённость"},{"Notice","Внимание"},{"Persuasion","Убеждение"},{"Stealth","Скрытность"},
            {"Fighting","Драка"},{"Shooting","Стрельба"},{"Healing","Лечение"},{"Intimidation","Запугивание"},{"Taunt","Насмешка"},{"Riding","Верховая езда"},
            {"Survival","Выживание"},{"Thievery","Воровство"},{"Repair","Ремонт"},{"Research","Поиск информации"},{"Occult","Оккультизм"},{"Academics","Академические знания"},
            {"Battle","Военное дело"},{"Driving","Вождение"},{"Boating","Судовождение"},{"Piloting","Пилотирование"},{"Language","Язык"},{"Gambling","Азартные игры"},
            {"Performance","Выступление"},{"Science","Наука"},{"Electronics","Электроника"},{"Spellcasting","Колдовство"},{"Faith","Вера"},{"Focus","Талант"},
            {"Psionics","Псионика"},{"Weird Science","Безумная наука"},{"Hacking","Хакерство"} };
        public static string R(string k)
        {
            string v;
            return k != null && ru.TryGetValue(k, out v) ? v : k;
        }
        /// <summary>Ключ сортировки по русскому алфавиту (ё считается как е).</summary>
        public static string SortKey(string key)
        {
            return R(key).ToLower().Replace('ё', 'е');
        }
        public static List<Skill> Sorted(List<Skill> list)
        {
            var r = new List<Skill>(list);
            r.Sort((a, b) => string.CompareOrdinal(SortKey(a.name), SortKey(b.name)));
            return r;
        }

        static Weapon W(string n, string dmg, string skill, int rof = 1, int r1 = 0, int r2 = 0, int r3 = 0, int reach = 0, int parry = 0, int ap = 0, bool two = false, bool shot = false)
        {
            return new Weapon { name = n, dmg = dmg, skill = skill, rof = rof, r1 = r1, r2 = r2, r3 = r3, reach = reach, parry = parry, ap = ap, twoHanded = two, shotgun = shot };
        }

        public static readonly Weapon[] Weapons = {
            W("Безоружный", "Str", "Fighting"), W("Кастет", "Str+d4", "Fighting"), W("Нож/кинжал", "Str+d4", "Fighting"),
            W("Дубинка лёгкая", "Str+d4", "Fighting"), W("Дубинка тяжёлая", "Str+d6", "Fighting"), W("Посох", "Str+d4", "Fighting", reach: 1, parry: 1, two: true),
            W("Булава", "Str+d6", "Fighting"), W("Топор простой", "Str+d6", "Fighting"), W("Топор боевой", "Str+d8", "Fighting"),
            W("Боевой молот", "Str+d6", "Fighting", ap: 1), W("Двуручный молот", "Str+d10", "Fighting", two: true),
            W("Меч короткий", "Str+d6", "Fighting"), W("Меч длинный", "Str+d8", "Fighting"), W("Меч двуручный", "Str+d10", "Fighting", two: true),
            W("Катана", "Str+d6+1", "Fighting", two: true), W("Шпага/рапира", "Str+d4", "Fighting", parry: 1),
            W("Копьё", "Str+d6", "Fighting", reach: 1, parry: 1, two: true), W("Алебарда", "Str+d8", "Fighting", reach: 1, two: true), W("Пика", "Str+d8", "Fighting", reach: 2, two: true),
            W("Лук", "2d6", "Shooting", 1, 12, 24, 48, two: true), W("Длинный лук", "2d6", "Shooting", 1, 15, 30, 60, two: true), W("Арбалет лёгкий", "2d6", "Shooting", 1, 10, 20, 40, two: true),
            W("Арбалет", "2d6", "Shooting", 1, 15, 30, 60, two: true), W("Арбалет тяжёлый", "2d8", "Shooting", 1, 15, 30, 60, ap: 2, two: true),
            W("Метательный нож", "Str+d4", "Athletics", 1, 3, 6, 12), W("Дротик/метательное копьё", "Str+d6", "Athletics", 1, 3, 6, 12), W("Метательный топорик", "Str+d6", "Athletics", 1, 3, 6, 12),
            W("Пистолет (9 мм)", "2d6", "Shooting", 1, 12, 24, 48), W("Кольт 1911", "2d6+1", "Shooting", 1, 12, 24, 48, ap: 1),
            W("Помповое ружьё", "3d6", "Shooting", 1, 12, 24, 48, shot: true, two: true), W("Винтовка (Гаранд)", "2d8", "Shooting", 1, 24, 48, 96, ap: 2, two: true),
            W("Автомат М-16", "2d8", "Shooting", 3, 24, 48, 96, ap: 2, two: true), W("Пистолет-пулемёт MP5", "2d6", "Shooting", 3, 12, 24, 48) };
        public static Weapon FindWeapon(string n)
        {
            foreach (var w in Weapons)
                if (w.name == n)
                    return w;
            return null;
        }
        public static readonly string[] ShieldNames = { "Нет", "Малый (+1)", "Средний (+2)", "Большой (+3)" };
        public static readonly string[] ArmorNames = { "Нет", "Кожаная (+1)", "Кольчуга (+2)", "Латы (+3)" };
    }
}
