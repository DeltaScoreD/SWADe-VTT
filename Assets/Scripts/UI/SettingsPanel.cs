using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Swade
{
    public class SettingsPanel : MonoBehaviour
    {
        public Desk ui;
        public Windows field, display, objects, details, cam;
        public TMP_Text width, height, light, surface, grid, snap, speed, names, dice;
        public TMP_Text coordinates, size, opacity, layer, visibility, lockLabel, actions, objectName;
        public RectTransform mapControls, gmTools, scaling, characterTools;
        public Button hide, copy, remove, rotate;
        public RowList list;
        string id;
        World S => ui.S;
        Piece Current => S.Piece(id);
        public void Field()
        {
            field.Show();
            RefreshBoard();
        }
        public void RefreshBoard()
        {
            if (!field.Visible)
                return;
            var b = S.board;
            width.text = b.width.ToString();
            height.text = b.height.ToString();
            light.text = b.light.ToString("0.0");
            grid.text = b.grid ? "Сетка включена" : "Сетка отключена";
            snap.text = b.snap ? "Привязка включена" : "Без привязки";
            surface.text = new[] { "Камень", "Мох", "Сланец" }[b.surface];
        }
        public void Board(string key)
        {
            int direction = key.EndsWith("-") ? -1 : 1;
            key = key.TrimEnd('-', '+');
            ui.room.Submit(new Command("board", key: key, n: direction * (key == "light" ? 1 : 2)));
        }
        public void Center()
        {
            ui.camera.Center();
            cam.Hide();
        }
        public void CameraPanel()
        {
            cam.Show();
            speed.text = ui.camera.Speed.ToString("0");
        }
        public void Speed(int n)
        {
            ui.camera.Speed += n;
            CameraPanel();
        }
        public void Display()
        {
            display.Show();
            names.text = ui.view.ShowNames ? "Подписи включены" : "Подписи отключены";
            dice.text = ui.view.ShowDice ? "3D-кубики включены" : "3D-кубики отключены";
        }
        public void ShowNames()
        {
            ui.view.ShowNames = !ui.view.ShowNames;
            Display();
        }
        public void ShowDice()
        {
            ui.view.ShowDice = !ui.view.ShowDice;
            Display();
        }
        string Title(Piece p) => S.Hero(p.sheet)?.name ?? (p.kind switch
        {
            "map" => PlayerPrefs.GetString("map." + p.asset, "Карта"),
            "line" => "Линия",
            "note" => p.text,
            _ => p.asset.Replace('_', ' ')
        });
        public void Objects()
        {
            objects.Show();
            list.Begin();
            foreach (var p in S.pieces)
                list.Add((p.hidden ? "Скрыто  ·  " : "") + Title(p) + $"   {p.x:0.#}, {p.z:0.#}", "Выбрать", () =>
                {
                    ui.input.Select(p.id);
                    ui.camera.Frame(BoardView.At(p));
                    objects.Hide();
                    Object(p.id);
                });
            list.End();
        }
        public void Object(string key)
        {
            id = key;
            details.Show();
            RefreshObject();
        }
        public void RefreshObject()
        {
            if (objects.Visible)
                Objects();
            if (!details.Visible)
                return;
            var p = Current;
            if (p == null)
            {
                details.Hide();
                return;
            }
            var c = S.Hero(p.sheet);
            bool gm = ui.room.Host, edit = !p.locked && (gm || c?.Can(ui.room.Self) == true);
            objectName.text = Title(p);
            coordinates.text = $"X {p.x:0.#}    Y {p.elevation:0.#}    Z {p.z:0.#}   /   {p.pitch:0}°  {p.yaw:0}°  {p.roll:0}°";
            gmTools.Show(gm);
            hide.Show(p.kind != "token");
            copy.interactable = !p.locked;
            remove.Show(edit);
            rotate.Show(edit && p.kind != "note");
            lockLabel.text = p.locked ? "Разблокировать" : "Заблокировать";
            visibility.text = p.hidden ? "Показать" : "Скрыть";
            scaling.Show(edit && gm && p.kind is "prop" or "token" or "map");
            mapControls.Show(gm && edit && p.kind == "map");
            size.text = p.size.ToString("0.##");
            opacity.text = p.alpha.ToString("P0");
            layer.text = p.layer.ToString();
            characterTools.Show(edit && c != null);
            if (c != null)
                actions.text = c.used + " / " + c.actions + "    ·    " + c.moved.ToString("0.#") + " из " + c.Pace + " кл.";
        }
        public void Edit(string key)
        {
            var p = Current;
            if (p == null)
                return;
            var dir = key.EndsWith("-") ? -1 : 1;
            key = key.TrimEnd('+', '-');
            if (key == "rotate")
            {
                ui.room.Submit(new Command("rotate", id, n: 45 * dir));
                return;
            }
            if (key == "drop")
            {
                ui.Confirm("Убрать с поля «" + Title(p) + "»?", () => ui.room.Submit(new Command("drop", p.id)));
                return;
            }
            if (key == "size" || key == "alpha" || key == "layer" || key == "copy" || key == "hide" || key == "lock")
            {
                int n = key == "size" ? (p.kind == "map" ? 100 : 25) : key == "alpha" ? 10 : 1;
                ui.room.Submit(new Command("object", id, key, dir * n));
                return;
            }
            var c = S.Hero(p.sheet);
            if (c == null)
                return;
            if (key == "test" || key == "heal")
            {
                details.Hide();
                ui.input.Target(c, key);
                return;
            }
            if (key == "bag")
            {
                ui.sheets.Inventory(c.id);
                return;
            }
            ui.room.Submit(new Command(key, c.id, n: key == "actions" ? c.actions + dir : 0));
        }
    }
}
