using UnityEngine;

namespace Swade
{
    public sealed class BoardPicker : MonoBehaviour
    {
        [SerializeField] private Camera mainCamera;
        [SerializeField] private SessionDataCheck session;
        [SerializeField, Min(1)] private float lineHitPixels = 12;

        private World State => session.Room.State;
        internal float LineHitPixels => lineHitPixels;

        internal bool Ground(Vector2 screen, out Vector3 position)
        {
            Ray ray = mainCamera.ScreenPointToRay(screen);
            Plane plane = new Plane(Vector3.up, Vector3.zero);
            bool hit = plane.Raycast(ray, out float distance);
            position = ray.GetPoint(distance);
            return hit && Mathf.Abs(position.x) <= State.board.width * .5f
                       && Mathf.Abs(position.z) <= State.board.height * .5f;
        }

        internal string Pick(Vector2 screen, bool edit)
        {
            if (!edit)
            {
                string stroke = LineAt(screen);
                if (stroke != null) return stroke;
            }

            // Между Esc и следующим щелчком может не быть шага физики.
            // Синхронизируем коллайдеры только при выборе, до запроса к физической сцене.
            Physics.SyncTransforms();
            float nearest = float.PositiveInfinity;
            string selected = null;
            foreach (RaycastHit hit in Physics.RaycastAll(mainCamera.ScreenPointToRay(screen)))
            {
                if (hit.distance >= nearest) continue;
                Piece candidate = State.Piece(hit.collider.gameObject.name);
                if (candidate == null || candidate.kind == "line") continue;
                if (candidate.kind == "map" && !edit) continue;
                nearest = hit.distance;
                selected = candidate.id;
            }
            return selected;
        }

        internal bool ProjectLine(Piece line, out Vector2 start, out Vector2 end)
        {
            Vector3 first = mainCamera.WorldToScreenPoint(BoardView.At(line));
            Vector3 last = mainCamera.WorldToScreenPoint(BoardView.LineEnd(line));
            start = first;
            end = last;
            return first.z > 0 && last.z > 0;
        }

        internal string LineAt(Vector2 point)
        {
            string selected = null;
            float nearest = lineHitPixels;
            foreach (Piece piece in State.pieces)
            {
                if (piece.kind != "line") continue;
                if (!ProjectLine(piece, out Vector2 start, out Vector2 end)) continue;
                float distance = DistanceToSegment(point, start, end);
                if (distance >= nearest) continue;
                nearest = distance;
                selected = piece.id;
            }
            return selected;
        }

        internal static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float projection = Vector2.Dot(point - start, segment) / Mathf.Max(.0001f, segment.sqrMagnitude);
            return Vector2.Distance(point, start + segment * Mathf.Clamp01(projection));
        }
    }
}
