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
        private Character SelectedCharacter => interfaceController.S.Hero(First?.sheet);

        internal void Refresh(bool visible)
        {
            Piece piece = First;
            Character character = SelectedCharacter;
            bool host = interfaceController.room.Host;
            bool show = visible && piece != null && (host || character != null);
            gameObject.SetActive(show);
            if (!show) return;

            bool editable = selection.CanEdit(piece);
            bool spatial = piece.kind == "map" || piece.kind == "prop";
            bool handles = editable && spatial && selection.Ids.Count == 1;
            interfaceController.openSheet.Show(character != null);
            interfaceController.translate.Show(handles);
            interfaceController.spin.Show(handles);
            interfaceController.deletePiece.Show(editable);
            interfaceController.rotate.Show(editable && !spatial && piece.kind != "note");
            interfaceController.roll.Show(editable && character != null);
            interfaceController.attack.Show(editable && character != null);
            interfaceController.states.Show(editable && character != null);
            interfaceController.bindSheet.Show(host && editable && character == null && piece.kind == "token");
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

        public void OpenCharacterSheet()
        {
            if (SelectedCharacter != null) interfaceController.sheets.Open(First.sheet);
        }

        public void OpenCheck()
        {
            if (SelectedCharacter != null) interfaceController.sheets.Check(First.sheet);
        }

        public void ChooseAttackTarget()
        {
            if (SelectedCharacter != null) interfaceController.input.Target(SelectedCharacter, "attack");
        }

        public void OpenStates()
        {
            if (SelectedCharacter != null) interfaceController.sheets.States(First.sheet);
        }

        public void CreateCharacter()
        {
            if (First != null) interfaceController.library.Create(First.asset, First.id);
        }

        public void OpenProperties()
        {
            if (First != null) interfaceController.Details(First.id);
        }
    }
}
