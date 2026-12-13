using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Swade
{
    public enum BoardTool { Select, Move, Measure, Edit, Line, Note, Erase }

    // Кнопки и клавиши меняют один и тот же режим.
    public sealed class ToolController : MonoBehaviour
    {
        [Serializable]
        private class Binding
        {
            public BoardTool tool;
            public Key shortcut;
            public Button button;
            public bool hostOnly;
            public string hint;
        }

        [SerializeField] private Desk interfaceController;
        [SerializeField] private Binding[] bindings;
        public BoardTool Active { get; private set; }
        private bool folded;

        internal bool ManipulatesObjects =>
            Active == BoardTool.Select || Active == BoardTool.Move || Active == BoardTool.Edit;

        public void SelectObjects() => Choose(BoardTool.Select);
        public void MoveObjects() => Choose(BoardTool.Move);
        public void MeasureDistance() => Choose(BoardTool.Measure);
        public void EditMap() => Choose(BoardTool.Edit);
        public void DrawLine() => Choose(BoardTool.Line);
        public void AddNote() => Choose(BoardTool.Note);
        public void EraseLines() => Choose(BoardTool.Erase);

        internal void CheckShortcut(Keyboard keyboard)
        {
            foreach (Binding binding in bindings)
            {
                if (binding.shortcut == Key.None) continue;
                if (!keyboard[binding.shortcut].wasPressedThisFrame) continue;
                Choose(binding.tool);
                return;
            }
        }

        private void Choose(BoardTool requested)
        {
            foreach (Binding binding in bindings)
            {
                if (binding.tool != requested) continue;
                if (binding.hostOnly && !interfaceController.room.Host) return;
                interfaceController.input.CancelGesture();
                Active = requested;
                RefreshToolbar();
                interfaceController.Hint(binding.hint ?? "");
                interfaceController.input.Refresh();
                return;
            }
        }

        public void Fold()
        {
            folded = !folded;
            RefreshToolbar();
        }

        private void RefreshToolbar()
        {
            foreach (Binding binding in bindings)
            {
                bool accessible = !binding.hostOnly || interfaceController.room.Host;
                binding.button.Show(accessible && !folded);
                binding.button.Mark(binding.tool == Active);
            }
            interfaceController.foldIcon.text = folded ? "+" : "−";
            interfaceController.drawOptions.Show(Active == BoardTool.Line || Active == BoardTool.Erase);
        }
    }
}
