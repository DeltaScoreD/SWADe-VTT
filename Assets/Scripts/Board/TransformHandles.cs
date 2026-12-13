using UnityEngine;
using UnityEngine.InputSystem;

namespace Swade
{
    // Центр и ориентация хранятся в модели. До отпускания мыши показываем локальный предпросмотр.
    public sealed class TransformHandles : MonoBehaviour
    {
        public Desk ui;
        public Transform moveRoot, rotateRoot;
        public LineRenderer[] arrows, rings;
        public float handlePixels = 105, hitPixels = 11;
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
        Camera Cam => ui.setup.view;
        Vector2 ScreenAt(Vector3 pos) => Cam.WorldToScreenPoint(pos);
        public void Mode(bool rotate)
        {
            if (Dragging)
                Cancel();
            Rotating = rotate;
            moveRoot.Show(!rotate);
            rotateRoot.Show(rotate);
            ui.translate.Mark(!rotate);
            ui.spin.Mark(rotate);
        }
        public void Cancel()
        {
            if (Dragging && ui.S.Piece(id) is Piece piece)
                ui.view.Pose(piece.id, BoardView.At(piece), BoardView.Angles(piece));
            axis = -1;
            ui.camera.dragging = false;
            ui.Hint("");
        }
        public static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            var delta = b - a;
            return Vector2.Distance(p, a + delta * Mathf.Clamp01(Vector2.Dot(p - a, delta) / Mathf.Max(.0001f, delta.sqrMagnitude)));
        }
        public int Pick(Vector2 point)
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
                    float d = Distance(point, previous, current);
                    if (d < distance)
                    {
                        best = i;
                        distance = d;
                    }
                    previous = current;
                }
            }
            return best;
        }
        float Angle(Vector2 point)
        {
            var v = point - ScreenAt(origin);
            return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        }
        // Проекция кольца выглядит как эллипс. Измеряем реальный угол в плоскости кольца.
        Vector3 RingRadius(Vector2 point)
        {
            var ray = Cam.ScreenPointToRay(point);
            var normal = axes[axis];
            if (Mathf.Abs(Vector3.Dot(ray.direction, normal)) < .025f)
                return Vector3.zero;
            var plane = new Plane(normal, origin);
            return plane.Raycast(ray, out float distance) ? (ray.GetPoint(distance) - origin).normalized : Vector3.zero;
        }
        public bool Process(Piece piece, bool enabledForTool)
        {
            bool allowed = enabledForTool && piece != null && !piece.locked && ui.room.Host && piece.kind is "map" or "prop";
            if (!allowed || piece.id != id)
            {
                if (Dragging)
                    Cancel();
                id = allowed ? piece.id : null;
                gameObject.SetActive(allowed);
                if (!allowed)
                    return false;
                Mode(false);
            }
            if (!Dragging)
                position = BoardView.At(piece);
            transform.position = position;
            float depth = Cam.WorldToScreenPoint(position).z;
            transform.localScale = Vector3.one * (Mathf.Max(.1f, depth) * 2 * Mathf.Tan(.5f * Cam.fieldOfView * Mathf.Deg2Rad) * handlePixels / Cam.pixelHeight);
            var m = Mouse.current;
            var k = Keyboard.current;
            if (m == null || ui.Typing())
                return false;
            var point = m.position.ReadValue();
            if (Dragging)
            {
                if (k?.escapeKey.wasPressedThisFrame == true || m.rightButton.wasPressedThisFrame)
                {
                    Cancel();
                    return true;
                }
                bool snap = k?.leftCtrlKey.isPressed == true;
                var direction = axes[axis];
                if (Rotating)
                {
                    float degrees = Mathf.DeltaAngle(startAngle, Angle(point));
                    if (Vector3.Dot(direction, Cam.transform.forward) < 0)
                        degrees = -degrees;
                    var now = RingRadius(point);
                    if (radius != Vector3.zero && now != Vector3.zero)
                        degrees = Vector3.SignedAngle(radius, now, direction);
                    if (snap)
                        degrees = Mathf.Round(degrees / 15) * 15;
                    angles = (Quaternion.AngleAxis(degrees, direction) * rotation).eulerAngles;
                    ui.Hint("XYZ   " + angles.ToString("F0") + "°   ·   Ctrl 15°   ·   Esc отмена");
                }
                else
                {
                    float amount = Vector2.Dot(point - start, screenAxis) / Mathf.Max(.01f, screenAxis.sqrMagnitude);
                    if (snap)
                        amount = Mathf.Round(amount * 2) * .5f;
                    position = origin + direction * amount;
                    position.x = Mathf.Clamp(position.x, -ui.S.board.width / 2f, ui.S.board.width / 2f);
                    position.z = Mathf.Clamp(position.z, -ui.S.board.height / 2f, ui.S.board.height / 2f);
                    position.y = Mathf.Clamp(position.y, BoardView.Base(piece), 50 + BoardView.Base(piece));
                    ui.Hint("XYZ   " + position.ToString("F2") + "   ·   Ctrl 0,5   ·   Esc отмена");
                }
                ui.view.Pose(id, position, angles);
                transform.position = position;
                if (!m.leftButton.isPressed)
                {
                    axis = -1;
                    ui.camera.dragging = false;
                    ui.Hint("");
                    ui.room.Submit(new Command("pose", id) { x = position.x, z = position.z, height = position.y - BoardView.Base(piece), u = angles.x, angle = angles.y, v = angles.z });
                }
                return true;
            }
            if (k?.gKey.wasPressedThisFrame == true)
                Mode(false);
            if (k?.tKey.wasPressedThisFrame == true)
                Mode(true);
            if (!m.leftButton.wasPressedThisFrame || ui.Over() || depth < .2f)
                return false;
            axis = Pick(point);
            if (axis < 0)
                return false;
            ui.camera.dragging = true;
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
