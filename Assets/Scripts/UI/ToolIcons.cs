using UnityEngine;
using UnityEngine.EventSystems;

namespace Swade
{
    public class ToolIcons : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Desk desk;
        public string hint;
        public void OnPointerEnter(PointerEventData e)
        {
            desk.tooltip.text = hint;
            var p = ((RectTransform)desk.tooltip.transform.parent);
            p.Show(true);
            var local = (Vector2)desk.root.InverseTransformPoint(transform.position);
            p.Position(new Vector2(local.x - p.rect.width * .5f - 49, local.y));
        }
        public void OnPointerExit(PointerEventData e) => Clear();
        void OnDisable()
        {
            if (desk && desk.tooltip)
                Clear();
        }
        void Clear() => desk.tooltip.transform.parent.Show(false);
    }
}
