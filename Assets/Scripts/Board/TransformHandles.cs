using UnityEngine;

namespace Swade
{
    // Центр и ориентация хранятся в модели. До отпускания мыши показываем локальный предпросмотр.
    public sealed class TransformHandles : MonoBehaviour
    {
        [Header("Ссылки сцены")]
        [SerializeField] private Desk interfaceController;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform moveRoot, rotateRoot;
        [SerializeField, Tooltip("Порядок осей X, Y, Z")] private LineRenderer[] arrows, rings;
        [Header("Размер в пикселях")]
        [SerializeField, Min(10)] private float handlePixels = 105;
        [SerializeField, Min(1)] private float hitPixels = 11;
        [Header("Привязка с Ctrl")]
        [SerializeField, Min(.01f)] private float distanceStep = .5f;
        [SerializeField, Range(1,90)] private int angleStep = 15;
        public bool Rotating
        {
            get; private set;
        }
        public bool Dragging => axis >= 0;
        int axis = -1;
        string id;
        Vector3 origin, position, angles;
        Quaternion rotation;
        Vector2 start, screenAxis;
        float startAngle;
        Vector3 radius;
        static readonly Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };

        Vector2 ScreenAt(Vector3 pos) => mainCamera.WorldToScreenPoint(pos);
        public void Mode(bool rotate)
        {
            if (Dragging)
                Cancel();
            Rotating = rotate;
            moveRoot.Show(!rotate);
            rotateRoot.Show(rotate);
            interfaceController.translate.Mark(!rotate);
            interfaceController.spin.Mark(rotate);
        }
        public void Cancel()
        {
            if (Dragging && interfaceController.S.Piece(id) is Piece piece)
                interfaceController.view.Pose(piece.id, BoardView.At(piece), BoardView.Angles(piece));
            axis = -1;
            interfaceController.Hint("");
        }
        private int Pick(Vector2 point)
        {
            int best = -1;
            float distance = hitPixels;
            var lines = Rotating ? rings : arrows;
            for (int i = 0; i < 3; i++)
            {
                var line = lines[i];
                var previous = ScreenAt(line.transform.TransformPoint(line.GetPosition(0)));
                for (int j = 1; j < line.positionCount; j++)
                {
                    var current = ScreenAt(line.transform.TransformPoint(line.GetPosition(j)));
                    float distanceToLine = BoardPicker.DistanceToSegment(point, previous, current);
                    if (distanceToLine < distance)
                    {
                        best = i;
                        distance = distanceToLine;
                    }
                    previous = current;
                }
            }
            return best;
        }
        float Angle(Vector2 point)
        {
            Vector2 offset = point - ScreenAt(origin);
            return Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
        }
        // Проекция кольца выглядит как эллипс. Измеряем реальный угол в плоскости кольца.
        Vector3 RingRadius(Vector2 point)
        {
            var ray = mainCamera.ScreenPointToRay(point);
            var normal = axes[axis];
            if (Mathf.Abs(Vector3.Dot(ray.direction, normal)) < .025f)
                return Vector3.zero;
            var plane = new Plane(normal, origin);
            return plane.Raycast(ray, out float distance) ? (ray.GetPoint(distance) - origin).normalized : Vector3.zero;
        }
        internal bool Process(Piece piece, bool enabledForTool, BoardPointer pointer)
        {
            bool allowed = enabledForTool && piece != null && !piece.locked && interfaceController.room.Host && piece.kind is "map" or "prop";
            if (!allowed || piece.id != id)
            {
                if (Dragging)
                    Cancel();
                id = allowed ? piece.id : null;
                if (gameObject.activeSelf != allowed) gameObject.SetActive(allowed);
                if (!allowed)
                    return false;
                Mode(false);
            }
            if (!Dragging)
                position = BoardView.At(piece);
            transform.position = position;
            float depth = mainCamera.WorldToScreenPoint(position).z;
            // Сохраняем размер гизмо на экране при приближении камеры.
            float halfAngle = .5f * mainCamera.fieldOfView * Mathf.Deg2Rad;
            float worldHeight = Mathf.Max(.1f, depth) * 2 * Mathf.Tan(halfAngle);
            transform.localScale = Vector3.one * (worldHeight * handlePixels / mainCamera.pixelHeight);
            Vector2 point = pointer.Position;
            if (Dragging)
            {
                if (pointer.Cancel)
                {
                    Cancel();
                    return true;
                }
                bool snap = pointer.Control;
                var direction = axes[axis];
                if (Rotating)
                {
                    float degrees = Mathf.DeltaAngle(startAngle, Angle(point));
                    if (Vector3.Dot(direction, mainCamera.transform.forward) < 0)
                        degrees = -degrees;
                    Vector3 currentRadius = RingRadius(point);
                    if (radius != Vector3.zero && currentRadius != Vector3.zero)
                        degrees = Vector3.SignedAngle(radius, currentRadius, direction);
                    if (snap)
                        degrees = Mathf.Round(degrees / angleStep) * angleStep;
                    angles = (Quaternion.AngleAxis(degrees, direction) * rotation).eulerAngles;
                    interfaceController.Hint("XYZ   " + angles.ToString("F0") + "°   ·   Ctrl " + angleStep + "°   ·   Esc отмена");
                }
                else
                {
                    float amount = Vector2.Dot(point - start, screenAxis) / Mathf.Max(.01f, screenAxis.sqrMagnitude);
                    if (snap)
                        amount = Mathf.Round(amount / distanceStep) * distanceStep;
                    position = origin + direction * amount;
                    position.x = Mathf.Clamp(position.x, -interfaceController.S.board.width / 2f, interfaceController.S.board.width / 2f);
                    position.z = Mathf.Clamp(position.z, -interfaceController.S.board.height / 2f, interfaceController.S.board.height / 2f);
                    position.y = Mathf.Clamp(position.y, BoardView.Base(piece), 50 + BoardView.Base(piece));
                    interfaceController.Hint("XYZ   " + position.ToString("F2") + "   ·   Ctrl " + distanceStep + "   ·   Esc отмена");
                }
                interfaceController.view.Pose(id, position, angles);
                transform.position = position;
                if (!pointer.Held)
                {
                    if (!pointer.Released || pointer.OverUI)
                    {
                        Cancel();
                        return true;
                    }
                    axis = -1;
                    interfaceController.Hint("");
                    interfaceController.room.Submit(new Command("pose", id) { x = position.x, z = position.z, height = position.y - BoardView.Base(piece), u = angles.x, angle = angles.y, v = angles.z });
                }
                return true;
            }
            if (!pointer.Pressed || pointer.OverUI || depth < .2f)
                return false;
            axis = Pick(point);
            if (axis < 0)
                return false;

            origin = position;
            start = point;
            angles = BoardView.Angles(piece);
            rotation = Quaternion.Euler(angles);
            startAngle = Angle(point);
            radius = Rotating ? RingRadius(point) : Vector3.zero;
            screenAxis = ScreenAt(origin + axes[axis]) - ScreenAt(origin);
            return true;
        }
    }
}
