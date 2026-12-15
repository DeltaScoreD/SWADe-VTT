using UnityEngine;
using UnityEngine.InputSystem;

namespace Swade
{
    // В одном кадре линейка, ластик и гизмо видят одно и то же состояние мыши.
    internal readonly struct BoardPointer
    {
        internal readonly Vector2 Position;
        internal readonly bool Pressed, Released, Held, RightPressed, Control, OverUI, Cancel;

        internal BoardPointer(Mouse mouse, Keyboard keyboard, Desk ui)
        {
            Position = mouse.position.ReadValue();
            Pressed = mouse.leftButton.wasPressedThisFrame;
            Released = mouse.leftButton.wasReleasedThisFrame;
            Held = mouse.leftButton.isPressed;
            RightPressed = mouse.rightButton.wasPressedThisFrame;
            Control = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
            OverUI = ui.Over(Position);
            Cancel = RightPressed || keyboard?.escapeKey.wasPressedThisFrame == true;
        }
    }

    // Один активный жест получает ввод до отпускания кнопки или явной отмены.
    public sealed class BoardInput : MonoBehaviour
    {
        [Header("Стол и интерфейс")]
        [SerializeField] private Desk interfaceController;
        [SerializeField] private BoardPicker picker;
        [SerializeField] private ContextMenuController context;
        [SerializeField] private ToolController tools;
        [Header("Объекты")]
        [SerializeField] private TokenSelection selection;
        [SerializeField] private TokenMovement movement;
        [SerializeField] private TokenRotation rotation;
        [SerializeField] private TransformHandles handles;
        [Header("Инструменты")]
        [SerializeField] private RulerTool ruler;
        [SerializeField] private DrawingTool drawing;
        [SerializeField] private EraserTool eraser;
        [Header("Мышь")]
        [SerializeField, Min(1)] private float dragThresholdPixels = 4;

        private bool pressed;
        private bool dragging;
        private Vector2 pressPoint;
        private Vector3 origin;
        private Room Room => interfaceController.room;
        internal Piece First => selection.First;
        public bool CapturesPointer => pressed || handles.Dragging || eraser.Active;

        internal void ResetTools() => tools.SelectObjects();

        internal void Drop(Vector2 position, string kind, string asset)
        {
            if (interfaceController.Over(position) || !picker.Ground(position, out Vector3 point))
            {
                interfaceController.Toast("Перетащите на игровое поле");
                return;
            }
            Place(kind, asset, point);
        }

        internal void Place(string kind, string asset, Vector3 point)
        {
            Room.Submit(new Command("place", key: kind, text: asset) { x = point.x, z = point.z });
        }

        internal void Select(string id)
        {
            CancelGesture();
            selection.Select(id);
            Refresh();
        }

        internal string[] SelectedIds() => new System.Collections.Generic.List<string>(selection.Ids).ToArray();

        internal void Refresh()
        {
            context.Refresh(tools.ManipulatesObjects && !dragging && !handles.Dragging);
        }

        internal void CancelGesture()
        {
            if (handles.Dragging) handles.Cancel();
            if (dragging && tools.ManipulatesObjects) movement.Finish(false);
            pressed = dragging = false;
            eraser.Cancel();
            ruler.Clear();
        }

        internal void Tick()
        {
            context.Follow();
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse == null || interfaceController.Typing())
            {
                if (CapturesPointer)
                {
                    CancelGesture();
                    Refresh();
                }
                return;
            }

            var pointer = new BoardPointer(mouse, keyboard, interfaceController);
            bool showHandles = tools.ManipulatesObjects && selection.Ids.Count == 1;
            if (handles.Process(First, showHandles && !pressed, pointer))
            {
                Refresh();
                return;
            }
            if (keyboard != null && HandleKeyboard(keyboard, pointer.Control)) return;
            if (pointer.RightPressed && (!tools.ManipulatesObjects || pressed))
            {
                tools.SelectObjects();
                return;
            }
            if (tools.Active == BoardTool.Erase)
            {
                eraser.Erase(pointer);
                return;
            }
            if (!pressed && !pointer.Pressed && !pointer.RightPressed) return;

            if (!pressed && pointer.OverUI) return;
            bool onBoard = picker.Ground(pointer.Position, out Vector3 point) && !pointer.OverUI;
            if (!pressed && !BeginGesture(pointer, onBoard, point)) return;
            UpdateGesture(pointer, onBoard, point);
        }

        private bool HandleKeyboard(Keyboard keyboard, bool control)
        {
            if (keyboard.f1Key.wasPressedThisFrame) interfaceController.ToggleHud();
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (pressed || tools.Active != BoardTool.Select) tools.SelectObjects();
                else if (interfaceController.CloseTop()) return true;
                else if (interfaceController.library.Visible) interfaceController.library.Hide();
                else Select(null);
                return true;
            }
            tools.CheckShortcut(keyboard);
            if (pressed) return false;

            if (control && keyboard.zKey.wasPressedThisFrame)
            {
                drawing.UndoLastLine();
                return true;
            }
            if (!tools.ManipulatesObjects) return false;
            if (keyboard.deleteKey.wasPressedThisFrame) selection.DeleteSelectedTokens();
            if (keyboard.qKey.wasPressedThisFrame) rotation.RotateSelected();
            if (handles.gameObject.activeSelf)
            {
                if (keyboard.gKey.wasPressedThisFrame) handles.Mode(false);
                if (keyboard.tKey.wasPressedThisFrame) handles.Mode(true);
            }
            return false;
        }

        private bool BeginGesture(BoardPointer pointer, bool onBoard, Vector3 point)
        {
            origin = point;
            if (tools.Active == BoardTool.Note)
            {
                if (onBoard)
                {
                    tools.SelectObjects();
                    interfaceController.Note(origin);
                }
                return false;
            }
            if (tools.ManipulatesObjects)
            {
                string id = picker.Pick(pointer.Position, tools.Active == BoardTool.Edit);
                if (!SelectAtPointer(id, pointer)) return false;
            }
            pressPoint = pointer.Position;
            pressed = onBoard && pointer.Pressed;
            return pressed;
        }

        private bool SelectAtPointer(string id, BoardPointer pointer)
        {
            if (id == null)
            {
                Select(null);
                return false;
            }
            if (pointer.Control)
            {
                selection.Toggle(id);
                Refresh();
                return false;
            }
            if (!selection.Contains(id)) Select(id);
            Piece piece = Room.State.Piece(id);
            if (pointer.RightPressed)
            {
                if (Room.Host || selection.CanEdit(piece)) interfaceController.Details(id);
                return false;
            }
            return selection.CanMoveAll();
        }

        private void UpdateGesture(BoardPointer pointer, bool onBoard, Vector3 point)
        {
            bool crossedThreshold = Vector2.Distance(pointer.Position, pressPoint) > dragThresholdPixels;
            if (onBoard && (dragging || crossedThreshold))
            {
                if (!dragging)
                {
                    dragging = true;
                    Refresh();
                }
                if (tools.ManipulatesObjects)
                {
                    if (!selection.CanMoveAll())
                    {
                        CancelGesture();
                        Refresh();
                        return;
                    }
                    movement.Preview(point - origin);
                }
                else ruler.Measure(origin, point);
            }
            if (pointer.Held) return;
            bool commit = onBoard && pointer.Released;
            pressed = false;
            if (!dragging) return;
            dragging = false;
            if (tools.ManipulatesObjects) movement.Finish(commit);
            else if (tools.Active == BoardTool.Line && commit)
                drawing.Draw(origin, point);
            ruler.Clear();
            interfaceController.Hint("");
            Refresh();
        }
    }
}
