using System.Collections.Generic;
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
        public TMP_Text result, round, acting;
        public RectTransform strip, roundDetails;
        public Button next, privateNote;
        public Button[] filters;
        [Header("Необязательная карточка в Canvas")]
        public TMP_Text cardRank, cardSuit;
        public GameObject gmControls;
        public RowList entries, slots;
        string filter = "";
        Battle B => ui.S.battle;
        public void OpenTray() => tray.Show();
        private readonly List<int> selectedDice = new List<int>();

        // Это имя уже назначено шести кнопкам в Game. Щелчок добавляет кость в набор.
        public void ThrowDie(int sides)
        {
            if (!TableDice.Supported(sides)) return;
            int count = TableDice.Space(sides);
            foreach (int die in selectedDice) count += TableDice.Space(die);
            if (count > TableDice.Capacity)
            {
                ui.Toast("Лоток вмещает 8 костей. D100 занимает два места.");
                return;
            }
            selectedDice.Add(sides);
            DisplaySelection();
        }

        public void RemoveDie(int sides)
        {
            selectedDice.Remove(sides);
            DisplaySelection();
        }

        public void ClearDice()
        {
            selectedDice.Clear();
            DisplaySelection();
            result.text = "";
            ui.view.ClearDice();
        }

        private void DisplaySelection()
        {
            if (selectedDice.Count == 0) expression.Value("", true);
            else expression.Value(SelectionText(), true);
            ui.view.PreviewDice(selectedDice);
        }

        private string SelectionText()
        {
            return "d" + string.Join(" + d", selectedDice);
        }

        public void RollSelected()
        {
            if (selectedDice.Count == 0)
            {
                ui.Toast("Сначала выберите кости");
                return;
            }
            ui.room.Submit(new Command("tray") { diceSides = selectedDice.ToArray() });
        }

        public void Journal()
        {
            journal.Show();
            privateNote.Show(ui.room.Host);
            Filter(filter);
        }
        public void Filter(string value)
        {
            filter = value;
            int idx = System.Array.IndexOf(new[] { "", "Стол", "Кости", "Ход" }, filter);
            for (int i = 0; i < filters.Length; i++)
                filters[i].Mark(i == idx);
            entries.Begin();
            for (int i = ui.S.log.Count - 1; i >= 0; i--)
            {
                var e = ui.S.log[i];
                if (filter == "" || filter == e.category)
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
        // На тёмной панели чёрные масти выводятся светлым текстом.
        string CardText(int card)
        {
            string label = Initiative.Label(card);
            return Initiative.Red(card) ? "<color=#FF7878>" + label + "</color>" : label;
        }

        void RefreshOrder()
        {
            slots.Begin();
            for (int i = 0; i < B.slots.Count; i++)
            {
                int index = i;
                var slot = B.slots[i];
                string label = CardText(slot.card) + "   " + ui.S.Piece(slot.pieceId).Name;
                if (i == B.turn) label = "Ход   •   " + label;
                slots.Add(label, "Ход", ui.room.Host && i != B.turn ? () => ui.room.Submit(new Command("turn", n: index)) : null);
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
            if (!d.reset && string.IsNullOrEmpty(d.battle) && d.pieces.Count == 0) return;
            strip.Show(B.Current != null);
            if (B.Current == null)
            {
                initiative.Hide();
                return;
            }
            var piece = ui.S.Piece(B.Current.pieceId);
            round.text = "Раунд " + B.round;
            int card = B.Current.card;
            if (cardRank && cardSuit)
            {
                cardRank.text = Initiative.Rank(card);
                cardSuit.text = Initiative.Suit(card);
                cardRank.color = cardSuit.color = Initiative.Red(card) ? new Color(.72f,.08f,.12f) : Color.black;
                acting.text = piece.Name;
            }
            else acting.text = CardText(card) + "  " + piece.Name;
            next.Show(ui.room.Host || piece.owner == ui.room.Self);
            if (initiative.Visible) RefreshOrder();
        }
    }
}
