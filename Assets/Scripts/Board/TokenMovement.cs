using UnityEngine;

namespace Swade
{
    public sealed class TokenMovement : MonoBehaviour
    {
        [SerializeField] private SessionDataCheck session;
        [SerializeField] private TokenSelection selection;
        [SerializeField] private BoardView board;

        internal Vector3 Offset { get; private set; }

        internal void Preview(Vector3 delta)
        {
            Piece first = selection.First;
            if (first == null) return;

            Board settings = session.Room.State.board;
            if (first.kind == "token" && settings.snap)
            {
                delta.x = settings.Bound(first.x + delta.x, settings.width) - first.x;
                delta.z = settings.Bound(first.z + delta.z, settings.height) - first.z;
            }
            Offset = delta;
            foreach (string id in selection.Ids)
                board.Preview(id, delta);
        }

        internal void Finish(bool commit)
        {
            Vector3 delta = Offset;
            Offset = Vector3.zero;
            bool submitted = commit && selection.CanMoveAll();
            if (submitted)
            {
                foreach (string id in selection.Ids)
                {
                    Piece piece = session.Room.State.Piece(id);
                    session.Room.Submit(new Command("move", id)
                    {
                        x = piece.x + delta.x,
                        z = piece.z + delta.z
                    });
                }
            }
            // После отмены модель и коллайдер должны вернуться одновременно.
            // При сетевой команде ждём изменения состояния без резкого скачка к исходной клетке.
            bool immediate = !submitted || session.Room.Host;
            foreach (string id in selection.Ids)
                board.Preview(id, Vector3.zero, immediate);
        }
    }
}
