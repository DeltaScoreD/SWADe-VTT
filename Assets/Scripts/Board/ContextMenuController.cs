using UnityEngine;

namespace Swade
{
    // Меню находится на самой панели Selection. Оно следует за первым выбранным объектом.
    public sealed class ContextMenuController : MonoBehaviour
    {
        [SerializeField] private Desk interfaceController;
        [SerializeField] private TokenSelection selection;
        [SerializeField] private BoardView board;
        [SerializeField, Min(0)] private float tokenGap = 60;
        [SerializeField, Min(0)] private float handlesGap = 182;

        private Piece First => selection.First;

        internal void Refresh(bool visible)
        {
            Piece piece = First;
            bool token = piece?.kind == "token";
            bool host = interfaceController.room.Host;
            bool show = visible && piece != null && (host || selection.CanEdit(piece));
            gameObject.SetActive(show);
            if (!show) return;

            bool editable = selection.CanEdit(piece);
            bool spatial = piece.kind == "map" || piece.kind == "prop";
            bool handles = editable && spatial && selection.Ids.Count == 1;
            interfaceController.renameToken.Show(editable && token);
            interfaceController.translate.Show(handles);
            interfaceController.spin.Show(handles);
            interfaceController.deletePiece.Show(editable);
            interfaceController.rotate.Show(editable && !spatial && piece.kind != "note");
            interfaceController.attack.Show(editable && token);
            interfaceController.gear.Show(editable && token);
            interfaceController.details.Show(host || editable);
            Follow();
        }

        internal void Follow()
        {
            if (!gameObject.activeSelf || First == null) return;
            bool spatial = First.kind == "map" || First.kind == "prop";
            float gap = spatial ? handlesGap : tokenGap;
            Vector2 point = board.Panel(BoardView.At(First));
            ((RectTransform)transform).Position(point - Vector2.up * gap);
        }

        public void RenameToken()
        {
            if (First != null) interfaceController.RenameToken(First);
        }

        public void PlayAttack()
        {
            if (First != null) interfaceController.room.Submit(new Command("animate", First.id));
        }

        public void ToggleGear()
        {
            if (First != null) interfaceController.room.Submit(new Command("gear", First.id));
        }

        public void OpenProperties()
        {
            if (First != null) interfaceController.Details(First.id);
        }
    }
}
