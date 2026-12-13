using System.Collections.Generic;
using UnityEngine;

namespace Swade
{
    public sealed class TokenSelection : MonoBehaviour
    {
        [SerializeField] private SessionDataCheck session;
        private readonly List<string> identifiers = new();

        internal IReadOnlyList<string> Ids => identifiers;
        internal Piece First
        {
            get
            {
                if (identifiers.Count == 0) return null;
                return session.Room.State.Piece(identifiers[0]);
            }
        }

        internal void Clear() => identifiers.Clear();
        internal bool Contains(string id) => identifiers.Contains(id);
        internal void Remove(string id) => identifiers.Remove(id);

        internal void Select(string id)
        {
            Clear();
            if (id != null) identifiers.Add(id);
        }

        internal void Toggle(string id)
        {
            if (!identifiers.Remove(id)) identifiers.Add(id);
        }

        internal bool CanEdit(Piece piece)
        {
            if (piece == null || piece.locked) return false;
            Room room = session.Room;
            if (room.Host) return true;
            Character character = room.State.Hero(piece.sheet);
            return character != null && character.Can(room.Self);
        }

        internal bool CanMoveAll()
        {
            if (identifiers.Count == 0) return false;
            foreach (string id in identifiers)
                if (!CanEdit(session.Room.State.Piece(id))) return false;
            return true;
        }

        public void DeleteSelectedTokens()
        {
            // Submit может синхронно удалить элемент из выделения у ведущего.
            foreach (string id in identifiers.ToArray())
            {
                if (CanEdit(session.Room.State.Piece(id)))
                    session.Room.Submit(new Command("drop", id));
            }
        }
    }
}
