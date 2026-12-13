using UnityEngine;

namespace Swade
{
    public sealed class TargetSelection : MonoBehaviour
    {
        [SerializeField] private Desk interfaceController;
        private string actorId;
        private string operation;
        internal bool Active => actorId != null;

        internal void Begin(Character actor, string action)
        {
            actorId = actor.id;
            operation = action;
            interfaceController.Hint("Выберите цель на поле   •   Esc для отмены");
        }

        internal void Resolve(Piece target)
        {
            if (target == null || interfaceController.S.Hero(target.sheet) == null) return;
            interfaceController.sheets.Confirm(actorId, target.sheet, operation);
            Cancel();
        }

        internal void Cancel()
        {
            actorId = null;
            interfaceController.Hint("");
        }
    }
}
