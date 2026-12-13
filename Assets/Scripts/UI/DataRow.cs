using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

namespace Swade
{
    public class DataRow : MonoBehaviour
    {
        public TMP_Text label, primaryText, secondaryText;
        public Button primary, secondary;
        public RawImage preview;
        Action first, other;
        public void Bind(string text, string caption, Action a, string second, Action b)
        {
            label.text = text;
            first = a;
            other = b;
            if (primary)
            {
                primary.Show(a != null);
                primaryText.text = caption ?? "";
            }
            if (secondary)
            {
                secondary.Show(b != null);
                secondaryText.text = second ?? "";
            }
            if (preview)
                preview.Show(false);
        }
        public void Primary() => first?.Invoke();
        public void Secondary() => other?.Invoke();
    }
}
