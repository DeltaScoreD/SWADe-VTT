using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

namespace Swade
{
    // Скрипт закреплён на заголовке. Положение и размер самого окна редактируются в Canvas.
    public sealed class Windows : MonoBehaviour, IBeginDragHandler, IDragHandler, IPointerDownHandler
    {
        public RectTransform frame, content;
        public Button close, minimise;
        float height;
        Vector2 origin, start;
        public void OnPointerDown(PointerEventData e) => frame.SetAsLastSibling();
        public void OnBeginDrag(PointerEventData e)
        {
            origin = frame.anchoredPosition;
            start = e.position;
        }
        public void OnDrag(PointerEventData e)
        {
            frame.anchoredPosition = origin + (e.position - start) / frame.GetComponentInParent<Canvas>().scaleFactor;
            Clamp();
        }
        public void Clamp()
        {
            var area = (RectTransform)frame.parent;
            var extents = Vector2.Max(Vector2.zero, (area.rect.size - frame.rect.size) * .5f - Vector2.one * 5);
            frame.anchoredPosition = Vector2.Min(extents, Vector2.Max(-extents, frame.anchoredPosition));
        }
        public void Show()
        {
            frame.gameObject.SetActive(true);
            if (!content.gameObject.activeSelf)
                Fold();
            frame.SetAsLastSibling();
            Clamp();
        }
        public void Hide() => frame.gameObject.SetActive(false);
        public void Fold()
        {
            bool fold = content.gameObject.activeSelf;
            if (fold)
                height = frame.rect.height;
            var previous = frame.rect.height;
            content.gameObject.SetActive(!fold);
            frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, fold ? ((RectTransform)transform).rect.height : height);
            frame.anchoredPosition += Vector2.up * ((previous - frame.rect.height) * .5f);
            Clamp();
        }
        public bool Visible => frame.gameObject.activeSelf;
    }

    public static class CanvasControls
    {
        public static void Show(this Component c, bool show)
        {
            if (c.gameObject.activeSelf != show)
                c.gameObject.SetActive(show);
        }
        public static void Value(this TMP_InputField field, string value, bool force = false)
        {
            if (force || !field.isFocused)
                field.SetTextWithoutNotify(value ?? "");
        }
        public static int Number(this TMP_InputField field, int fallback = 0) => int.TryParse(field.text, out var n) ? n : fallback;
        public static void Mark(this Button b, bool active)
        {
            b.image.color = active ? new Color(.51f, .35f, .18f) : new Color(.188f, .188f, .224f);
        }
        public static void Position(this RectTransform rect, Vector2 pos)
        {
            var half = ((RectTransform)rect.parent).rect.size * .5f;
            var margin = half - rect.rect.size * .5f - Vector2.one * 8;
            rect.anchoredPosition = Vector2.Min(margin, Vector2.Max(-margin, pos));
        }
    }
    // Только повторяемые данные получают экземпляры их префаба. Сами панели хранятся в Game.
    [Serializable]
    public class RowList
    {
        public RectTransform content;
        public DataRow prefab;
        public TMP_Text empty;
        readonly List<DataRow> pool = new();
        int used;
        public void Begin() => used = 0;
        public DataRow Add(string label, string caption = null, Action click = null, string second = null, Action alternate = null)
        {
            if (used == pool.Count)
                pool.Add(UnityEngine.Object.Instantiate(prefab, content));
            var row = pool[used++];
            row.Show(true);
            row.Bind(label, caption, click, second, alternate);
            return row;
        }
        public void End()
        {
            for (int i = used; i < pool.Count; i++)
                pool[i].Show(false);
            if (empty)
                empty.Show(used == 0);
        }
    }
}
