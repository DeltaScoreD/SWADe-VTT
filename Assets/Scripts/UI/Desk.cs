using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

namespace Swade
{
    public class Desk : MonoBehaviour
    {
        [Header("Сцена")]
        public RectTransform root, names, windowLayer;
        public CanvasGroup hud;
        public GraphicRaycaster raycaster;
        public Library library;
        public Activity activity;
        public SettingsPanel settings;
        [Header("Инструменты и выбор")]
        public TransformHandles handles;
        public RectTransform context, drawOptions;
        public Button translate, spin, deletePiece;
        public Button[] tools;
        public Button renameToken, gear, rotate, attack, details;
        public TMP_Text foldIcon, connection, tooltip, hint, toast;
        public Image connectionDot;
        public Color online, offline;
        [Header("Комната")]
        public Windows session, people, saves, confirm, note;
        public TMP_InputField campaign, slot, noteText;
        public TMP_Text confirmMessage, sessionState;
        public Button hostOnly, battle;
        public TMP_Text battleText;
        public RectTransform hostControls;
        public RowList participants, files;
        [NonSerialized] public SessionDataCheck setup;
        [Header("Поле")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private BoardInput boardInput;
        public BoardView view => boardView;
        public BoardInput input => boardInput;
        [NonSerialized] public FlyCamera camera;
        public Room room => setup.Room;
        public World S => room.State;
        string editingToken;
        float hide;
        Vector3 notePosition;
        Action confirmed;
        PointerEventData pointer;
        readonly List<RaycastResult> hits = new();
        public bool Typing()
        {
            var current = EventSystem.current?.currentSelectedGameObject;
            return current && current.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }
        public bool Over() => Mouse.current != null && Over(Mouse.current.position.ReadValue());
        public bool Over(Vector2 pos)
        {
            if (!EventSystem.current || !hud.blocksRaycasts)
                return false;
            pointer ??= new PointerEventData(EventSystem.current);
            pointer.position = pos;
            hits.Clear();
            raycaster.Raycast(pointer, hits);
            return hits.Count > 0;
        }
        public void Connect(SessionDataCheck game)
        {
            setup = game;
            camera = setup.navigation;
            hostOnly.Show(room.Host);
            hostControls.Show(room.Host);
            room.Message += Toast;
            room.Changed += Changed;
            Changed(new Diff().Take(S, true, true));
        }
        public void Disconnect()
        {
            if (!setup || setup.Room == null)
                return;
            room.Message -= Toast;
            room.Changed -= Changed;
        }
        public void ToggleHud()
        {
            hud.blocksRaycasts = hud.interactable = !hud.blocksRaycasts;
            hud.alpha = hud.interactable ? 1 : 0;
        }
        public void HideWindows()
        {
            foreach (Transform t in windowLayer)
                t.gameObject.SetActive(false);
        }
        public bool CloseTop()
        {
            for (int i = windowLayer.childCount - 1; i >= 0; i--)
            {
                var item = windowLayer.GetChild(i).gameObject;
                if (item.activeSelf)
                {
                    item.SetActive(false);
                    return true;
                }
            }
            return false;
        }
        void Changed(Changes d)
        {
            if (d.reset)
            {
                HideWindows();
                library.Hide();
                input.ResetTools();
            }
            view.Apply(S, d);
            if (d.reset || d.pieces.Count + d.removed.Count > 0)
            {
                input.Refresh();
                settings.RefreshObject();
                library.Refresh();
            }
            if (people.Visible) RefreshPlayers();
            if (d.reset || !string.IsNullOrEmpty(d.board))
                settings.RefreshBoard();
            if (session.Visible)
                RefreshSession();
            activity.Refresh(d);
            if (!d.reset && d.log.Count > 0)
                Toast(d.log[d.log.Count - 1].message);
        }
        public void Tick()
        {
            if (connection.text != room.Status)
            {
                connection.text = room.Status;
                connectionDot.color = (room.Host ? room.Status.StartsWith("Ведущий") : room.Self != null) ? online : offline;
            }
            input.Tick();
            view.Tick();
            if (hide != 0 && Time.unscaledTime > hide)
            {
                hide = 0;
                toast.transform.parent.Show(false);
            }
        }
        public void Toast(string message)
        {
            toast.text = message;
            toast.transform.parent.Show(true);
            hide = Time.unscaledTime + 3.2f;
        }
        public void Hint(string text)
        {
            hint.text = text;
            hint.transform.parent.Show(text != "");
        }
        public void Safe(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e) { Toast(e.Message); }
        }
        public void Confirm(string title, Action ok)
        {
            confirmMessage.text = title;
            confirmed = ok;
            confirm.Show();
        }
        public void Proceed()
        {
            confirm.Hide();
            var ok = confirmed;
            confirmed = null;
            ok?.Invoke();
        }
        public void ExitRoom() => Confirm("Вернуться в меню? Несохранённые изменения будут потеряны.", () => SceneManager.LoadScene("Menu"));
        public void Details(string id) => settings.Object(id);
        public void Note(Vector3 p)
        {
            editingToken = null;
            notePosition = p;
            noteText.Value("", true);
            note.Show();
            noteText.ActivateInputField();
        }
        public void RenameToken(Piece piece)
        {
            editingToken = piece.id;
            noteText.Value(piece.Name, true);
            note.Show();
            noteText.ActivateInputField();
        }
        public void PlaceNote()
        {
            if (string.IsNullOrWhiteSpace(noteText.text))
            {
                Toast("Введите текст");
                return;
            }
            if (editingToken == null) input.Place("note", noteText.text, notePosition);
            else room.Submit(new Command("rename", editingToken, text: noteText.text));
            note.Hide();
        }
        public void Session()
        {
            session.Show();
            campaign.Value(S.title, true);
            RefreshSession();
        }
        void RefreshSession()
        {
            sessionState.text = room.Status + "  ·  " + S.players.Count + " за столом";
            battleText.text = S.battle.Current == null ? "Раздать карты" : "Порядок ходов";
        }
        public void Rename() => room.Submit(new Command("board", key: "title", text: campaign.text.Trim()));
        public void Battle()
        {
            if (S.battle.Current == null)
                room.Submit(new Command("start") { ids = input.SelectedIds() });
            else
                activity.Order();
            if (S.battle.Current != null)
                session.Hide();
        }
        public void People()
        {
            people.Show();
            RefreshPlayers();
        }
        void RefreshPlayers()
        {
            participants.Begin();
            foreach (var player in S.players)
            {
                var piece = input.First;
                string label = player.name + (player.host ? " · ведущий" : " · игрок") + " / " + player.id.Substring(0, 5);
                if (room.Host && piece?.kind == "token")
                {
                    if (piece.owner == player.id) label += " · " + piece.Name;
                    participants.Add(label, "Назначить", () => room.Submit(new Command("owner", piece.id, text: player.id)));
                }
                else participants.Add(label);
            }
            participants.End();
        }
        public void Saves()
        {
            saves.Show();
            slot.Value(S.title, true);
            files.Begin();
            foreach (var name in room.files.List())
                files.Add(name, "Загрузить", () => Load(name));
            files.End();
        }
        public void Load(string title) => Confirm("Открыть «" + title + "» и заменить текущую кампанию?", () => Safe(() => room.Load(room.files.Read(title))));
        public void Save()
        {
            string name = slot.text.Trim();
            void Write() => Safe(() => { room.files.Write(S, name); Saves(); library.Refresh(); Toast("Сохранено • " + name); });
            if (Array.Exists(room.files.List(), file => string.Equals(file, name, StringComparison.OrdinalIgnoreCase)))
                Confirm("Заменить «" + name + "»?", Write);
            else
                Write();
        }
    }
}
