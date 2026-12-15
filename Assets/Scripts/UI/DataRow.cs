using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Swade
{
    public class DataRow : MonoBehaviour
    {
        public TMP_Text label, primaryText;
        public Button primary;
        [Header("Только для SlotsRow")]
        public Button secondary;
        public Image background;
        public Color regular = new Color(.17f, .17f, .2f);
        public Color current = new Color(.36f, .25f, .14f);
        Action action, remove;

        public void Bind(string text, string caption, Action click)
        {
            label.text = text;
            action = click;
            if (!primary) return;
            primary.Show(click != null);
            primaryText.text = caption;
        }

        public void MarkTurn(bool active, Action onRemove)
        {
            background.color = active ? current : regular;
            remove = onRemove;
            secondary.Show(remove != null);
        }

        public void Secondary() => remove?.Invoke();
        public void Primary() => action?.Invoke();
    }
}
