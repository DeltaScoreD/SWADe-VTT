using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Swade
{
    public sealed class AssetTile : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Library library;
        public Button button;
        public RawImage preview;
        public TMP_Text label;
        public string kind, key, pieceId;
        public void Open() => library.OpenTile(this);
        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            library.Drag(this, e.position);
        }
        public void OnDrag(PointerEventData e) => library.Drag(this, e.position);
        public void OnEndDrag(PointerEventData e) => library.Drop(this, e.position);
    }
}
