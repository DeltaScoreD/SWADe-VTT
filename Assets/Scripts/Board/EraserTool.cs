using System.Collections.Generic;
using UnityEngine;

namespace Swade
{
    public sealed class EraserTool : MonoBehaviour
    {
        [SerializeField] private SessionDataCheck session;
        [SerializeField] private BoardPicker picker;
        private readonly List<string> hits = new();
        private Vector2? previous;

        internal bool Active => previous.HasValue;

        internal void Cancel() => previous = null;

        internal void Erase(BoardPointer pointer)
        {
            if (pointer.OverUI || (!pointer.Held && !pointer.Released))
            {
                Cancel();
                return;
            }
            if (!pointer.Pressed && !previous.HasValue) return;

            // Быстрый жест может пересечь весь штрих между соседними кадрами.
            Vector2 from = previous ?? pointer.Position;
            Vector2 to = pointer.Position;
            hits.Clear();
            foreach (Piece piece in session.Room.State.pieces)
            {
                if (piece.kind != "line" || piece.locked) continue;
                if (!picker.ProjectLine(piece, out Vector2 start, out Vector2 end)) continue;
                if (TouchesStroke(from, to, start, end)) hits.Add(piece.id);
            }
            foreach (string id in hits) session.Room.Submit(new Command("drop", id));
            previous = pointer.Held ? to : null;
        }

        private bool TouchesStroke(Vector2 from, Vector2 to, Vector2 start, Vector2 end)
        {
            Vector2 motion = to - from;
            Vector2 stroke = end - start;
            if (Mathf.Abs(Cross(motion, stroke)) > .0001f &&
                Cross(motion, start - from) * Cross(motion, end - from) <= 0 &&
                Cross(stroke, from - start) * Cross(stroke, to - start) <= 0)
                return true;

            float tolerance = picker.LineHitPixels;
            return BoardPicker.DistanceToSegment(to, start, end) < tolerance ||
                   BoardPicker.DistanceToSegment(start, from, to) < tolerance ||
                   BoardPicker.DistanceToSegment(end, from, to) < tolerance;
        }

        private static float Cross(Vector2 first, Vector2 second)
        {
            return first.x * second.y - first.y * second.x;
        }
    }
}
