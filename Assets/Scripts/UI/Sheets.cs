using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Swade
{
    public class Sheets : MonoBehaviour
    {
        [Serializable]
        public struct NoteField
        {
            public string key;
            public TMP_InputField input;
            public Button save;
            [NonSerialized] public string original;
        }
        [Serializable]
        public struct Stepper
        {
            public string key;
            public TMP_Text value;
            public Button down, up;
        }
        public Desk ui;
        public Windows sheet, bag, states, check, combat, owners, models;
        public RectTransform[] pages;
        public Button[] tabs;
        public StatLine[] attributes, skills;
        public NoteField[] fields;
        public Stepper[] step;
        public Button[] flags;
        public Button toggleType, assign, changeModel, delete, unshake, reroll, applyDamage;
        public RectTransform gmItems;
        public TMP_Text[] indicators;
        public TMP_Text title, points, skillPoints, ownerLabel, stateTitle, equipped, checkTitle, targetSummary, skillLabel, checkSkill;
        public TMP_InputField custom, damage, modifier, tn, attackMod;
        public RawImage portrait;
        public RowList players, items;
        public GameObject testOptions;
        public Button testEffect;
        public TMP_Text effectLabel;
        string current, rollId, stat, actor, target, op;
        int skillIndex, traitIndex, tab;
        bool vulnerable;
        public Character Hero => ui.S.Hero(current);
        bool GM => ui.room.Host;
        bool Can(Character c) => c != null && (GM || c.Can(ui.room.Self) && ui.S.Token(c.id)?.locked != true);
        public void Send(string op, string key = "", int n = 0, string text = "")
        {
            if (Hero != null)
                ui.room.Submit(new Command(op, current, key, n, text));
        }
        void FocusHero(string id)
        {
            if (id != current)
            {
                CloseAll();
                current = id;
            }
        }
        void CloseAll()
        {
            sheet.Hide();
            bag.Hide();
            states.Hide();
            owners.Hide();
            models.Hide();
        }
        public void Open(string id)
        {
            if (ui.S.Hero(id) == null)
                return;
            bool fresh = id != current || !sheet.Visible;
            FocusHero(id);
            sheet.Show();
            Tab(fresh ? 0 : tab);
            UpdateSheet(fresh);
        }
        public void Tab(int index)
        {
            tab = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].Mark(i == index);
                pages[i].Show(i == index);
            }
            if (Hero != null)
                UpdateSheet(false);
        }
        public void Refresh(Changes d)
        {
            if (d.reset || Hero == null)
            {
                CloseAll();
                current = null;
            }
            else if (d.characters.Any(c => c.id == current) || d.players?.Count > 0 || d.pieces.Any(p => p.sheet == current))
            {
                if (sheet.Visible)
                    UpdateSheet(false);
                if (bag.Visible)
                    UpdateBag();
                if (states.Visible)
                    UpdateStates();
                if (owners.Visible)
                    UpdatePlayers();
            }
            if (combat.Visible && (ui.S.Hero(actor) == null || ui.S.Hero(target) == null || ui.S.Token(actor) == null || ui.S.Token(target) == null))
                combat.Hide();
        }
        public void ChangeType() => Send("adjust", "wild");
        public void CycleStat(string command)
        {
            string key = command.TrimEnd('+', '-');
            Send("adjust", key, command.EndsWith("+") ? 1 : -1);
        }
        public void Reroll() => Send("reroll");
        public void Remove()
        {
            string id = current;
            ui.Confirm("Удалить лист и токен «" + Hero.name + "»?", () => ui.room.Submit(new Command("remove", id)));
        }
        public void Assign()
        {
            owners.Show();
            UpdatePlayers();
        }
        void UpdatePlayers()
        {
            players.Begin();
            players.Add("Без владельца", "Снять", () => { Send("owner"); owners.Hide(); });
            foreach (var p in ui.S.players)
                players.Add(p.name + "  /  " + p.id.Substring(0, 6), "Назначить", () => { Send("owner", text: p.id); owners.Hide(); });
            players.End();
        }
        public void SetModel(string key)
        {
            Send("model", text: key);
            models.Hide();
        }
        public void SaveField(int index)
        {
            var field = fields[index];
            string v = field.input.text;
            if (field.key == "name" && string.IsNullOrWhiteSpace(v))
            {
                ui.Toast("Введите имя");
                return;
            }
            fields[index].original = v;
            Send("field", field.key, text: v);
        }
        void UpdateSheet(bool force)
        {
            var c = Hero;
            title.text = c.name + "   ·   " + (c.wild ? "Дикая карта" : "Статист");
            bool can = Can(c);
            indicators[0].text = c.Pace.ToString();
            indicators[1].text = c.Parry.ToString();
            indicators[2].text = c.Toughness + " (" + c.Armor + ")";
            indicators[3].text = c.wounds.ToString();
            indicators[4].text = c.fatigue.ToString();
            indicators[5].text = c.bennies.ToString();
            ownerLabel.text = "Владелец   " + (ui.S.players.Find(p => p.id == c.owner)?.name ?? (c.owner == "" ? "Ведущий" : "Вне сети"));
            points.text = "Характеристики    " + c.AttributePoints + " / 5" + (c.AttributePoints > 5 ? "   •   превышен бюджет" : "");
            skillPoints.text = "Навыки    " + c.SkillPoints + " / 12" + (c.SkillPoints > 12 ? "   •   превышен бюджет" : "");
            portrait.texture = ui.setup.catalog.Find("token", c.model)?.thumbnail;
            toggleType.Show(GM);
            assign.Show(GM);
            delete.Show(GM);
            changeModel.Show(GM);
            reroll.Show(can);
            equipped.text = c.Weapon.name + "  ·  " + c.Weapon.dmg + "    /    Броня " + c.Armor + "    /    Щит " + c.Shield;
            foreach (var row in tab == 1 ? skills : attributes)
                row.Refresh(c, GM, can);
            for (int i = 0; i < fields.Length; i++)
            {
                ref var f = ref fields[i];
                bool edit = can && (GM || f.key is not ("injuries" or "group"));
                f.input.interactable = edit;
                f.save.Show(edit);
                string str = f.key switch
                {
                    "name" => c.name,
                    "description" => c.description,
                    "race" => c.race,
                    "group" => c.group,
                    "edges" => c.edges,
                    "hindrances" => c.hindrances,
                    "powers" => c.powers,
                    "injuries" => c.injuries,
                    _ => c.notes
                };
                if (force || f.original == null || f.input.text == f.original)
                    f.input.Value(str, force);
                f.original = str;
            }
        }
        public void CurrentStates() => States(current);
        public void States(string id)
        {
            FocusHero(id);
            states.Show();
            UpdateStates();
        }
        void UpdateStates()
        {
            var c = Hero;
            stateTitle.text = c.name + "    " + c.Status;
            foreach (var row in step)
            {
                row.value.text = (row.key switch
                {
                    "wounds" => c.wounds,
                    "fatigue" => c.fatigue,
                    "bennies" => c.bennies,
                    "pace" => c.pace,
                    "xp" => c.xp,
                    "tough" => c.toughMod,
                    _ => c.parryMod
                }).ToString();
                row.down.Show(GM);
                row.up.Show(GM);
            }
            var enabled = new[] { c.shaken, c.stunned, c.vulnerable, c.distracted, c.down, c.dead };
            for (int i = 0; i < flags.Length; i++)
            {
                flags[i].interactable = GM;
                flags[i].Mark(enabled[i]);
            }
            unshake.Show(Can(c) && c.shaken);
            damage.Show(GM);
            applyDamage.Show(GM);
        }
        public void Unshake() => Send("unshake");
        public void Damage() => Send("damage", n: damage.Number());
        public void CurrentBag() => Inventory(current);
        public void Inventory(string id)
        {
            FocusHero(id);
            bag.Show();
            UpdateBag();
        }
        void UpdateBag()
        {
            items.Begin();
            gmItems.Show(GM);
            foreach (var item in Hero.bag)
            {
                items.Add(item.name + (item.worn ? "   •   надето" : ""), item.worn ? "Снять" : "Надеть", Can(Hero) ? () => Send("equip", item.id) : null, "Убрать", GM ? () => Send("discard", item.id) : null);
            }
            items.End();
        }
        public void Give(string name)
        {
            if (name == "custom")
            {
                Send("give", "item", text: custom.text);
                custom.Value("", true);
                return;
            }
            int armor = Array.IndexOf(Data.ArmorNames, name);
            int shield = Array.IndexOf(Data.ShieldNames, name);
            Send("give", armor > 0 ? "armor" : shield > 0 ? "shield" : "weapon", Math.Max(0, Math.Max(armor, shield)), name);
        }
        static readonly string[] traits = Character.Attributes.Concat(Data.SkillList).ToArray();
        public void Check(string id, string key = "")
        {
            rollId = id;
            traitIndex = Math.Max(0, Array.IndexOf(traits, key));
            check.Show();
            modifier.Value("0", true);
            tn.Value("4", true);
            ChooseTrait(0);
        }
        public void ChooseTrait(int delta)
        {
            traitIndex = (traitIndex + delta + traits.Length) % traits.Length;
            var c = ui.S.Hero(rollId);
            if (c == null)
            {
                check.Hide();
                return;
            }
            stat = traits[traitIndex];
            checkTitle.text = c.name;
            var trait = c.Stat(stat);
            checkSkill.text = Data.R(stat) + "    " + (trait == null ? "d4−2" : "d" + trait.die + (trait.bonus == 0 ? "" : trait.bonus.ToString("+0;-0")));
        }
        public void Roll()
        {
            ui.room.Submit(new Command("trait", rollId, stat, modifier.Number(), tn: tn.Number(4)));
            check.Hide();
        }
        public void Confirm(string id, string goal, string operation)
        {
            actor = id;
            target = goal;
            op = operation;
            var a = ui.S.Hero(id);
            var b = ui.S.Hero(goal);
            if (a == null || b == null)
                return;
            if (a == b && operation == "attack")
            {
                ui.Toast("Выберите другого персонажа");
                return;
            }
            combat.Show();
            attackMod.Value("0", true);
            testOptions.SetActive(op == "test");
            targetSummary.text = a.name + " → " + b.name + "   •   " + ui.S.Token(id).Distance(ui.S.Token(goal)).ToString("0.#") + " кл.\n" +
              (op == "test" ? "Испытание" : op == "heal" ? "Лечение" : a.Weapon.name + "   •   " + a.Weapon.dmg);
            ChooseSkill(0);
        }
        public void ChooseSkill(int delta)
        {
            skillIndex = (skillIndex + delta + Data.SkillList.Length) % Data.SkillList.Length;
            skillLabel.text = Data.R(Data.SkillList[skillIndex]);
        }
        public void Effect()
        {
            vulnerable = !vulnerable;
            effectLabel.text = vulnerable ? "Уязвимость" : "Отвлечение";
        }
        public void Execute()
        {
            ui.room.Submit(new Command(op, actor, Data.SkillList[skillIndex], attackMod.Number(), vulnerable ? "vulnerable" : "", target));
            combat.Hide();
        }
    }
}
