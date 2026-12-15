using UnityEngine;

namespace Swade
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class RulerTool : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private Desk interfaceController;
        [SerializeField, Min(0)] private float lift = .09f;

        internal void Measure(Vector3 start, Vector3 end)
        {
            line.enabled = true;
            line.SetPosition(0, start + Vector3.up * lift);
            line.SetPosition(1, end + Vector3.up * lift);
            float distance = Vector3.Distance(start, end) / interfaceController.S.board.cellSize;
            interfaceController.Hint($"{distance:0.0} кл.   •   X {end.x:0.0}   Z {end.z:0.0}");
        }

        internal void Clear() => line.enabled = false;
    }
}
