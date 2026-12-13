using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Swade
{
    public class StatLine : MonoBehaviour
    {
        public string key;
        public Sheets sheet;
        public TMP_Text value;
        public Button check, down, up, less, more;
        public void Refresh(Character c, bool gm, bool can)
        {
            var k = c.Stat(key);
            value.text = k == null ? "d4−2" : ("d" + k.die + (k.bonus == 0 ? "" : k.bonus.ToString("+0;-0")));
            check.interactable = can;
            down.Show(gm);
            up.Show(gm);
            less.Show(gm);
            more.Show(gm);
            up.interactable = k == null || k.die < 12;
            down.interactable = k != null && (k.die > 4 || (Data.SkillAttr.ContainsKey(key) && System.Array.IndexOf(Data.CoreSkills, key) < 0));
            less.interactable = more.interactable = k != null;
        }
        public void Roll() => sheet.Check(sheet.Hero.id, key);
        public void Adjust(int delta)
        {
            int die = sheet.Hero.Die(key);
            sheet.Send("stat", key, die == 0 ? 4 : die == 4 && delta < 0 ? 0 : die + delta);
        }
        public void Bonus(int delta) => sheet.Send("bonus", key, sheet.Hero.Stat(key).bonus + delta);
    }
}
