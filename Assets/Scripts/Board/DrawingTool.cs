using UnityEngine;

namespace Swade
{
    public sealed class DrawingTool : MonoBehaviour
    {
        [SerializeField] private SessionDataCheck session;
        internal void Draw(Vector3 start, Vector3 end)
        {
            session.Room.Submit(new Command("place", key: "line")
            {
                x = start.x, z = start.z, u = end.x, v = end.z
            });
        }

        public void UndoLastLine()
        {
            Room room = session.Room;
            if (!room.Host) return;
            Piece last = room.State.pieces.FindLast(piece => piece.kind == "line" && !piece.locked);
            if (last == null)
            {
                session.desk.Toast("Нет доступных линий");
                return;
            }
            room.Submit(new Command("drop", last.id));
        }

        public void ConfirmClearLines()
        {
            session.desk.Confirm("Удалить все незаблокированные линии с поля?", ClearLines);
        }

        private void ClearLines() => session.Room.Submit(new Command("clearLines"));
    }
}
