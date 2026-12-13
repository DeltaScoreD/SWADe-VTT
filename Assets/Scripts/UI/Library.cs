using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Swade
{
    public class Library : MonoBehaviour
    {
        [Serializable]
        public class Shelf
        {
            public Button[] tabs;
            public TMP_InputField search;
            public RectTransform[] pages;
            public AssetTile[] models, props;
            public TMP_Text empty;
            public Button create, import, save;
        }
        public Desk ui;
        public RectTransform dock, ghost;
        public RawImage ghostPreview;
        public TMP_Text ghostName, previewTitle;
        public Shelf compact, full;
        public Windows manager, create, import;
        public TMP_InputField characterName, path;
        public AssetTile template;
        public RawImage portrait;
        public Button next, prev;
        public GameObject modelChoice;
        public bool Visible => dock.gameObject.activeSelf;
        public int Category { get; private set; } = 1;
        string bind, model;
        Shelf Active => manager.Visible ? full : compact;
        public void Hide()
        {
            dock.Show(false);
            manager.Hide();
            ghost.Show(false);
        }
        public void Toggle()
        {
            bool show = !Visible;
            Hide();
            if (show)
            {
                dock.Show(true);
                Select(ui.room.Host ? Category : 0);
            }
        }
        public void Expand()
        {
            dock.Show(false);
            manager.Show();
            Select(Category);
        }
        public void Select(int index)
        {
            if (!ui.room.Host)
                index = 0;
            Category = index;
            Active.search.Value("", true);
            Refresh();
            var scroll = Active.pages[index].GetComponentInParent<ScrollRect>();
            if (scroll)
            {
                scroll.StopMovement();
                scroll.normalizedPosition = Vector2.up;
            }
        }
        public void Refresh()
        {
            if (!Visible && !manager.Visible)
                return;
            var shelf = Active;
            for (int i = 0; i < shelf.tabs.Length; i++)
            {
                shelf.tabs[i].Show(ui.room.Host || i == 0);
                shelf.tabs[i].Mark(i == Category);
                shelf.pages[i].parent.parent.Show(i == Category);
            }
            shelf.create.Show(ui.room.Host && Category == 0);
            shelf.import.Show(Category == 2);
            shelf.save.Show(Category == 4);
            var page = shelf.pages[Category];
            if (Category == 0 || Category == 2 || Category == 4)
            {
                int j = 0;
                void Add(string title, string kind, string key, Texture texture, string sheet = "")
                {
                    var tile = j < page.childCount ? page.GetChild(j).GetComponent<AssetTile>() : Instantiate(template, page);
                    j++;
                    tile.library = this;
                    tile.kind = kind;
                    tile.key = key;
                    tile.sheet = sheet;
                    tile.label.text = title;
                    tile.preview.texture = texture;
                    tile.preview.Show(texture != null);
                    tile.Show(true);
                }
                if (Category == 0)
                {
                    foreach (var c in ui.S.characters)
                        Add(c.name, "token", c.model, ui.setup.catalog.Find("token", c.model)?.thumbnail, c.id);
                }
                else if (Category == 2)
                {
                    foreach (var file in Directory.GetFiles(ui.room.files.maps, "*.map"))
                    {
                        var key = Path.GetFileNameWithoutExtension(file);
                        if (Campaigns.IsKey(key))
                            Add(PlayerPrefs.GetString("map." + key, key.Substring(0, 6)), "map", key, ui.view.Texture(key));
                    }
                }
                else
                foreach (var name in ui.room.files.List())
                    Add(name, "scene", name, null);
                for (int k = j; k < page.childCount; k++)
                {
                    var tile = page.GetChild(k).GetComponent<AssetTile>();
                    tile.kind = "";
                    tile.Show(false);
                }
            }
            Filter();
        }
        public void Filter()
        {
            var shelf = Active;
            int count = 0;
            foreach (Transform child in shelf.pages[Category])
            {
                var tile = child.GetComponent<AssetTile>();
                if (!tile)
                    continue;
                bool shown = tile.kind != "" && tile.label.text.IndexOf(shelf.search.text.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
                tile.Show(shown);
                if (shown)
                    count++;
            }
            shelf.empty.Show(count == 0);
            if (count == 0)
                shelf.empty.text = shelf.search.text.Length > 0 ? "Ничего не найдено" : Category == 0 ? "Пока нет персонажей" : Category == 2 ? "Добавьте PNG или JPG" : "Пока нет сохранённых кампаний";
        }
        public void OpenTile(AssetTile t)
        {
            if (t.kind == "scene")
                ui.Load(t.key);
            else if (!string.IsNullOrEmpty(t.sheet))
                ui.sheets.Open(t.sheet);
            else if (t.kind == "token")
                Create(t.key);
            else
            {
                ui.input.Place(t.kind, t.key, Vector3.zero);
                Hide();
            }
        }
        public void Drag(AssetTile tile, Vector2 point)
        {
            ghostPreview.texture = tile.preview.texture;
            ghostPreview.Show(ghostPreview.texture != null);
            ghostName.text = tile.label.text;
            ghost.Show(true);
            ghost.position = point;
        }
        public void Drop(AssetTile tile, Vector2 point)
        {
            ghost.Show(false);
            if (ui.Over(point))
                return;
            if (tile.kind == "scene")
            {
                ui.Load(tile.key);
                return;
            }
            if (!string.IsNullOrEmpty(tile.sheet) && ui.S.Token(tile.sheet) != null)
            {
                var piece = ui.S.Token(tile.sheet);
                ui.input.Select(piece.id);
                ui.camera.Frame(BoardView.At(piece));
                Hide();
                ui.Toast("Персонаж уже на поле");
                return;
            }
            ui.input.Drop(point, tile.kind, tile.key, tile.sheet ?? "");
        }
        public void NewCharacter() => Create("Knight");
        public void Create(string key, string piece = "")
        {
            bind = piece;
            model = key;
            characterName.Value(key.Replace('_', ' '), true);
            modelChoice.SetActive(piece == "");
            create.Show();
            Choose(0);
            characterName.ActivateInputField();
        }
        public void Choose(int delta)
        {
            var models = ui.setup.catalog.models.FindAll(m => m.kind == "token");
            int index = (models.FindIndex(m => m.key == model) + delta + models.Count) % models.Count;
            var m = models[index];
            model = m.key;
            previewTitle.text = m.label;
            portrait.texture = m.thumbnail;
        }
        public void Submit(int wild)
        {
            int before = ui.S.characters.Count;
            ui.room.Submit(new Command("create", bind, model, wild, characterName.text.Trim()));
            if (ui.S.characters.Count == before)
                return;
            create.Hide();
            if (bind == "" && (Visible || manager.Visible))
                Select(0);
            else if (bind != "")
                ui.sheets.Open(ui.S.characters[before].id);
        }
        public void Import()
        {
            ui.Safe(() =>
            {
                var file = path.text.Trim(' ', '"');
                if (!File.Exists(file))
                {
                    ui.Toast("Файл не найден");
                    return;
                }
                var key = ui.room.files.Import(file);
                Table.Require(ui.view.Texture(key) != null, "Не удалось прочитать изображение");
                PlayerPrefs.SetString("map." + key, Path.GetFileNameWithoutExtension(file));
                import.Hide();
                Select(2);
            });
        }
    }
}
