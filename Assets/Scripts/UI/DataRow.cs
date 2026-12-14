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
        Action action;

        public void Bind(string text, string caption, Action click)
        {
            label.text = text;
            action = click;
            if (!primary) return;
            primary.Show(click != null);
            primaryText.text = caption;
        }

        public void Primary() => action?.Invoke();
    }
}
