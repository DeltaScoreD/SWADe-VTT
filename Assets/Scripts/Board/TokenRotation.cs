using UnityEngine;

namespace Swade
{
    // Дискретный поворот Q. Для пространственного вращения используется TransformHandles.
    public sealed class TokenRotation : MonoBehaviour
    {
        [SerializeField] private TokenSelection selection;
        [SerializeField] private SessionDataCheck session;
        [SerializeField, Range(1, 180)] private int stepDegrees = 45;

        public void RotateSelected()
        {
            foreach (string id in selection.Ids)
            {
                if (selection.CanEdit(session.Room.State.Piece(id)))
                    session.Room.Submit(new Command("rotate", id, n: stepDegrees));
            }
        }
    }
}
