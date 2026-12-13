using System.Collections.Generic;
using UnityEngine;

namespace Swade
{
    public class Figure
    {
        static readonly HashSet<string> Gear = new(){
            "1H_Sword_Offhand","Badge_Shield","Rectangle_Shield","Round_Shield","Spike_Shield","1H_Sword","2H_Sword",
            "1H_Axe_Offhand","Barbarian_Round_Shield","1H_Axe","2H_Axe","Mug","Spellbook","Spellbook_open","1H_Wand","2H_Staff",
            "Knife_Offhand","1H_Crossbow","2H_Crossbow","Knife","Throwable"};
        public static string GearNode(Transform t)
        {
            while (t != null)
            {
                if (Gear.Contains(t.name))
                    return t.name;
                t = t.parent;
            }
            return null;
        }
        readonly Dictionary<Renderer, string> gear = new();
        readonly Animator animator;
        readonly string model;
        string next = "Idle", active;
        float busy;
        public Figure(GameObject obj, string model)
        {
            animator = obj.GetComponentInChildren<Animator>();
            this.model = model;
            foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                var n = GearNode(r.transform);
                if (n != null)
                    gear[r] = n;
            }
            if (animator)
            {
                animator.Play("Idle", 0, 0);
                animator.Update(0);
            }
        }
        public void Dress(Character c)
        {
            bool two = c?.Weapon.twoHanded ?? false;
            string weapon = model switch
            {
                "Knight" => two ? "2H_Sword" : "1H_Sword",
                "Barbarian" => two ? "2H_Axe" : "1H_Axe",
                "Mage" => two ? "2H_Staff" : "1H_Wand",
                _ => c != null && !c.Weapon.Melee ? (two ? "2H_Crossbow" : "1H_Crossbow") : "Knife"
            };
            if (c != null && c.Equipped("weapon") == null)
                weapon = "";
            foreach (var pair in gear)
                pair.Key.enabled = pair.Value == weapon || c?.Shield > 0 && (pair.Value == "Round_Shield" || pair.Value == "Barbarian_Round_Shield");
            var pose = c?.dead == true ? "Death_A_Pose" : c?.down == true ? "Lie_Pose" : "Idle";
            if (next != pose)
            {
                next = pose;
                if (pose != "Idle")
                    Play(pose == "Lie_Pose" ? "Lie_Down" : "Death_A", 1.1f);
            }
        }
        public void Play(string clip, float duration = .75f)
        {
            if (animator && animator.HasState(0, Animator.StringToHash("Base Layer." + clip)))
            {
                animator.CrossFadeInFixedTime(clip, .09f, 0, 0);
                busy = Time.time + duration;
                active = clip;
            }
        }
        public void Tick(bool moving, bool running)
        {
            if (!animator || Time.time < busy)
                return;
            string clip = moving && next == "Idle" ? (running ? "Running_A" : "Walking_A") : next;
            if (active != clip)
                Play(clip, 0);
            else if (animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1 && !animator.IsInTransition(0) && next == "Idle")
                animator.Play(clip, 0, 0);
        }
    }
}
