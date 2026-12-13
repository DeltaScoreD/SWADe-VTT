using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Swade
{
    public class Interaction
    {
        readonly Desk ui;
        readonly BoardView board;
        readonly RectTransform context;
        Room Room => ui.room;
        World S => Room.State;
        List<string> Selected => board.selected;
        public Piece First => Selected.Count == 0 ? null : S.Piece(Selected[0]);
        string tool = "select", attacker, action, previous;
        readonly string[] tools = { "select", "move", "measure", "edit", "line", "note", "erase" };
        readonly Key[] shortcuts = { Key.V, Key.M, Key.R, Key.B, Key.L, Key.N, Key.E };
        bool folded, pressed, drag;
        Vector3 origin, offset;
        Vector2 down;
        Vector2? eraseFrom;
        readonly List<string> erased = new();
        float last;
        public Interaction(Desk ui)
        {
            this.ui = ui;
            board = ui.view;
            context = ui.context;
            SelectTool("select");
        }
        public void Fold()
        {
            folded = !folded;
            UpdateTools();
        }
        void UpdateTools()
        {
            for (int i = 0; i < tools.Length; i++)
            {
                ui.tools[i].Show(!folded && (i < 3 || Room.Host));
                ui.tools[i].Mark(tool == tools[i]);
            }
            ui.foldIcon.text = folded ? "+" : "−";
        }
        public void SelectTool(string key)
        {
            eraseFrom = null;
            Cancel();
            tool = key;
            UpdateTools();
            Refresh();
            ui.drawOptions.Show(key == "line" || key == "erase");
            Hint(key switch
            {
                "measure" => "Протяните линейку  ·  Esc для выхода",
                "erase" => "Проведите по линии, чтобы стереть её  ·  Esc для выхода",
                "line" => "Протяните отрезок  ·  Ctrl+Z отменить  ·  E ластик",
                "note" => "Укажите место заметки",
                "edit" => "Карты и объекты  ·  выберите на поле",
                "move" => "Перемещение  ·  потяните за объект",
                _ => ""
            });
        }
        void Hint(string value) => ui.Hint(value);
        public void Target(Character c, string op)
        {
            Cancel();
            attacker = c.id;
            context.Show(false);
            action = op;
            Hint("Выберите цель на поле   •   Esc для отмены");
        }
        bool Ground(out Vector3 point, Vector2? screen = null)
        {
            var ray = ui.setup.view.ScreenPointToRay(screen ?? Mouse.current.position.ReadValue());
            var plane = new Plane(Vector3.up, Vector3.zero);
            bool ok = plane.Raycast(ray, out float distance);
            point = ray.GetPoint(distance);
            return ok && Mathf.Abs(point.x) <= S.board.width * .5f && Mathf.Abs(point.z) <= S.board.height * .5f;
        }
        public void Drop(Vector2 position, string kind, string asset, string id = "")
        {
            if (ui.Over(position) || !Ground(out var point, position))
            {
                ui.Toast("Перетащите на игровое поле");
                return;
            }
            Place(kind, asset, point, id);
        }
        public void Place(string kind, string asset, Vector3 point, string id = "")
        {
            Room.Submit(new Command("place", id, kind, text: asset) { x = point.x, z = point.z });
        }
        bool Can(Piece p) => p != null && !p.locked && (Room.Host || S.Hero(p.sheet)?.Can(Room.Self) == true);
        void Cancel()
        {
            foreach (var id in Selected)
                board.Preview(id, Vector3.zero);
            offset = default;
            attacker = null;
            pressed = drag = ui.camera.dragging = false;
            board.ClearRuler();
            Refresh();
            Hint("");
        }
        public void Select(string id)
        {
            Selected.Clear();
            if (id != null)
                Selected.Add(id);
            Refresh();
        }
        public void Refresh()
        {
            var p = First;
            var c = S.Hero(p?.sheet);
            bool edit = Can(p);
            context.Show(p != null && !drag && attacker == null && tool != "measure" && tool != "line" && tool != "note" && tool != "erase" && (Room.Host || c != null));
            ui.openSheet.Show(c != null);
            bool spatial = edit && p.kind is "map" or "prop";
            ui.translate.Show(spatial);
            ui.spin.Show(spatial);
            ui.deletePiece.Show(edit);
            ui.rotate.Show(edit && !spatial && p.kind != "note");
            ui.roll.Show(edit && c != null);
            ui.attack.Show(edit && c != null);
            ui.states.Show(edit && c != null);
            ui.bindSheet.Show(edit && c == null && p.kind == "token" && Room.Host);
            ui.details.Show(Room.Host || edit);
            FollowSelection();
        }
        void FollowSelection()
        {
            if (First != null)
            {
                var pt = board.Panel(BoardView.At(First) + offset);
                bool spatial = First.kind is "map" or "prop";
                context.Position(pt - Vector2.up * (spatial ? 182 : 60));
            }
        }
        public void Rotate()
        {
            foreach (string id in Selected.ToArray())
                if (Can(S.Piece(id)))
                    Room.Submit(new Command("rotate", id, n: 45));
        }
        public void Delete()
        {
            var ids = Selected.Where(id => Can(S.Piece(id))).ToArray();
            foreach (var id in ids)
                Room.Submit(new Command("drop", id));
            if (ids.Length == 0)
                ui.Toast("Объект заблокирован или недоступен");
        }
        public void UndoLine()
        {
            var p = S.pieces.LastOrDefault(p => p.kind == "line" && !p.locked);
            if (p != null && Room.Host)
                Room.Submit(new Command("drop", p.id));
            else
                ui.Toast("Нет доступных линий");
        }
        public void Tick()
        {
            var k = Keyboard.current;
            var m = Mouse.current;

            FollowSelection();
            if (ui.handles.Process(First, !pressed && attacker == null && Selected.Count == 1 && tool is "select" or "move" or "edit"))
            {
                context.Show(!ui.handles.Dragging);
                return;
            }
            if (m == null || ui.Typing())
                return;
            if (k != null)
            {
                if (k.f1Key.wasPressedThisFrame)
                    ui.ToggleHud();
                if (k.escapeKey.wasPressedThisFrame)
                {
                    if (pressed || attacker != null || tool != "select")
                        SelectTool("select");
                    else if (ui.CloseTop())
                        return;
                    else if (ui.library.Visible)
                        ui.library.Toggle();
                    else
                        Select(null);
                    return;
                }
                for (int i = 0; i < tools.Length; i++)
                    if ((Room.Host || i < 3) && k[shortcuts[i]].wasPressedThisFrame)
                        SelectTool(tools[i]);
                if (Room.Host && k.leftCtrlKey.isPressed && k.zKey.wasPressedThisFrame)
                {
                    UndoLine();
                    return;
                }
                if (!pressed && Selected.Count > 0 && k.deleteKey.wasPressedThisFrame)
                {
                    Delete();
                    return;
                }
                if (k.qKey.wasPressedThisFrame)
                    Rotate();
            }
            bool ok = Ground(out var point);
            var screen = m.position.ReadValue();
            if (m.rightButton.wasPressedThisFrame && (tool == "erase" || tool == "line" || tool == "measure" || tool == "note" || attacker != null))
            {
                SelectTool("select");
                return;
            }
            if (tool == "erase")
            {
                if (ui.Over() || !m.leftButton.isPressed && !m.leftButton.wasReleasedThisFrame)
                    eraseFrom = null;
                else if (m.leftButton.wasPressedThisFrame || eraseFrom.HasValue)
                {
                    board.CrossedLines(eraseFrom ?? screen, screen, erased);
                    foreach (string line in erased)
                        Room.Submit(new Command("drop", line));
                    eraseFrom = m.leftButton.isPressed ? screen : null;
                }
                return;
            }
            if (!pressed && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) && !ui.Over())
            {
                var id = board.Pick(screen, tool == "edit");
                if (attacker != null)
                {
                    var c = S.Hero(S.Piece(id)?.sheet);
                    if (c != null)
                    {
                        ui.sheets.Confirm(attacker, c.id, action);
                        Cancel();
                    }
                    return;
                }
                if (!ok && id == null)
                {
                    Select(null);
                    return;
                }
                if (tool == "note" && ok)
                {
                    SelectTool("select");
                    ui.Note(point);
                    return;
                }
                if (tool != "measure" && tool != "line")
                {
                    if (k != null && (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed) && id != null)
                    {
                        if (!Selected.Remove(id))
                            Selected.Add(id);
                        Refresh();
                        return;
                    }
                    if (!Selected.Contains(id))
                        Select(id);
                    if (id == null)
                        return;
                    if (m.rightButton.wasPressedThisFrame)
                    {
                        if (Can(First) || Room.Host)
                            ui.Details(id);
                        return;
                    }
                    if (previous == id && Time.unscaledTime - last < .32f)
                    {
                        var p = S.Piece(id);
                        if (S.Hero(p.sheet) != null)
                            ui.sheets.Open(p.sheet);
                        else if (Room.Host && p.kind == "token")
                            ui.library.Create(p.asset, id);
                        previous = null;
                        return;
                    }
                    previous = id;
                    last = Time.unscaledTime;
                    if (!Selected.All(key => Can(S.Piece(key))))
                        return;
                }
                pressed = ok;
                origin = point;
                down = screen;
            }
            if (!pressed)
                return;
            if ((m.leftButton.isPressed || m.leftButton.wasReleasedThisFrame) && ok && !ui.Over() && (drag || (screen - down).sqrMagnitude > 16))
            {
                drag = ui.camera.dragging = true;
                context.Show(false);
                bool drawing = tool == "measure" || tool == "line";
                var from = drawing || First == null ? origin : BoardView.At(First);
                var to = from + point - origin;
                if (!drawing && S.board.snap && First?.kind == "token")
                {
                    to.x = S.board.Bound(to.x, S.board.width);
                    to.z = S.board.Bound(to.z, S.board.height);
                }
                offset = to - from;
                if (!drawing)
                    foreach (string id in Selected)
                        board.Preview(id, offset);
                board.Measure(from, to);
                Hint($"{offset.magnitude:0.0} кл.   •   X {to.x:0.0}   Z {to.z:0.0}");
            }
            if (!m.leftButton.isPressed)
            {
                if (drag && ok && !ui.Over())
                {
                    if (tool == "line")
                        Room.Submit(new Command("place", key: "line") { x = origin.x, z = origin.z, u = point.x, v = point.z });
                    else if (tool != "measure")
                        foreach (var id in Selected.ToArray())
                        {
                            var p = S.Piece(id);
                            if (p != null)
                                Room.Submit(new Command("move", id) { x = p.x + offset.x, z = p.z + offset.z });
                        }
                }
                offset = Vector3.zero;
                Cancel();
            }
        }
    }
}
