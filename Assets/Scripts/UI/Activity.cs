using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Swade
{
    public class Activity : MonoBehaviour
    {
        public Desk ui;
        public Windows tray, journal, initiative;
        public TMP_InputField expression, chat;
        public TMP_Text result, round, acting, pendingLabel;
        public RectTransform strip, pending, roundDetails;
        public RawImage[] cards;
        public Button next, accept, soak, privateNote;
        public Button[] filters;
        public GameObject gmControls;
        public RowList entries, slots;
        string filter = "";
        Battle B => ui.S.battle;
        public void OpenTray() => tray.Show();
        public void ThrowDie(int sides)
        {
            expression.Value("d" + sides, true);
            Roll(false);
        }
        public void Roll(bool explode) => ui.room.Submit(new Command("dice", ui.input.First?.sheet ?? "", text: expression.text, n: explode ? 1 : 0));
        public void Journal()
        {
            journal.Show();
            privateNote.Show(ui.room.Host);
            Filter(filter);
        }
        public void Filter(string value)
        {
            filter = value;
            int idx = System.Array.IndexOf(new[] { "", "Стол", "Кости", "Бой", "Ход" }, filter);
            for (int i = 0; i < filters.Length; i++)
                filters[i].Mark(i == idx);
            entries.Begin();
            foreach (var e in Enumerable.Reverse(ui.S.log).Where(e => filter == "" || filter == e.category))
            {
                entries.Add((e.secret ? "Личное" : e.category) + "   /   " + e.message);
            }
            entries.End();
        }
        public void Send(int privateEntry)
        {
            if (string.IsNullOrWhiteSpace(chat.text))
                return;
            ui.room.Submit(new Command("say", text: chat.text, n: privateEntry));
            chat.Value("", true);
        }
        public void Order()
        {
            initiative.Show();
            gmControls.SetActive(ui.room.Host);
            RefreshOrder();
        }
        public void Turn(string op) => ui.room.Submit(new Command(op));
        public void Fold() => roundDetails.Show(!roundDetails.gameObject.activeSelf);
        public void Resolve(string op) => ui.room.Submit(new Command(op, ui.S.damage.target));
        Texture Card(Slot slot) => Resources.Load<Texture2D>("Cards/" + Initiative.Image(slot.card).ToString("00"));
        void RefreshOrder()
        {
            slots.Begin();
            for (int i = 0; i < B.slots.Count; i++)
            {
                int index = i;
                var slot = B.slots[i];
                var text = string.Join(", ", slot.members.Select(id => ui.S.Hero(id)?.name));
                var row = slots.Add((i == B.turn ? "Ход   •   " : "") + Initiative.Label(slot.card) + "   " + text, "Ход", ui.room.Host && i != B.turn ? () => ui.room.Submit(new Command("turn", n: index)) : null);
                row.preview.Show(true);
                row.preview.texture = Card(slot);
            }
            slots.End();
        }
        public void Refresh(Changes d)
        {
            if (d.log.Count > 0)
            {
                if (journal.Visible)
                    Filter(filter);
                var roll = d.log.FindLast(e => e.category == "Кости");
                if (roll != null)
                    result.text = roll.message;
            }
            if (d.reset || !string.IsNullOrEmpty(d.battle) || d.characters.Count > 0)
            {
                strip.Show(B.Current != null);
                if (B.Current == null)
                    initiative.Hide();
                else
                {
                    round.text = "Раунд " + B.round;
                    acting.text = ui.S.Hero(B.Current.members[0]).name;
                    next.Show(ui.room.Host || B.Current.members.Any(id => ui.S.Hero(id).Can(ui.room.Self)));
                    for (int i = 0; i < cards.Length; i++)
                    {
                        bool show = B.turn + i < B.slots.Count;
                        cards[i].Show(show);
                        if (show)
                            cards[i].texture = Card(B.slots[B.turn + i]);
                    }
                    if (initiative.Visible)
                        RefreshOrder();
                }
            }
            var p = ui.S.damage;
            var t = ui.S.Hero(p.target);
            pending.Show(t != null);
            if (t != null)
            {
                pendingLabel.text = t.name + "   •   ран " + (p.wounds - p.soaked);
                bool can = ui.room.Host || t.Can(ui.room.Self);
                accept.Show(can);
                soak.Show(can && !p.critical && t.bennies > 0);
            }
        }
    }
}
