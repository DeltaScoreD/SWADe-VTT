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
        readonly List<Renderer> accessories = new();
        readonly Animator animator;
        readonly bool useTransitions;
        string current;

        public Figure(GameObject obj, string model)
        {
            animator = obj.GetComponentInChildren<Animator>();
            string accessory = model switch
            {
                "Knight" => "1H_Sword",
                "Barbarian" => "1H_Axe",
                "Mage" => "2H_Staff",
                "Skeleton_Mage" => "Skeleton_Mage_Hat",
                "Skeleton_Minion" => "Skeleton_Minion_Cloak",
                "Skeleton_Warrior" => "Skeleton_Warrior_Helmet",
                "Skeleton_Rogue" => "Skeleton_Rogue_Cape",
                _ => "Knife"
            };
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true))
            {
                string node = GearNode(renderer.transform);
                if (renderer.name == accessory) node = accessory;
                if (node == null) continue;
                renderer.enabled = false;
                if (node == accessory) accessories.Add(renderer);
            }
            if (!animator) return;
            bool moving = false, attack = false;
            foreach (var parameter in animator.parameters)
            {
                if (parameter.name == "IsMoving" && parameter.type == AnimatorControllerParameterType.Bool) moving = true;
                if (parameter.name == "Attack" && parameter.type == AnimatorControllerParameterType.Trigger) attack = true;
            }
            useTransitions = moving && attack;
            if (!useTransitions) ChangeState("Idle");
        }

        public void Dress(bool visible)
        {
            foreach (var item in accessories) item.enabled = visible;
        }

        public void Attack()
        {
            if (!animator) return;
            if (useTransitions) animator.SetTrigger("Attack");
            else ChangeState("1H_Melee_Attack_Chop");
        }

        public void Tick(bool moving)
        {
            if (!animator) return;
            if (useTransitions)
            {
                animator.SetBool("IsMoving", moving);
                return;
            }

            // В исходных контроллерах нет параметров. Оставляем их рабочими до настройки переходов.
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (animator.IsInTransition(0)) return;
            if (current == "1H_Melee_Attack_Chop" && state.normalizedTime < 1) return;
            string next = moving ? "Walking_A" : "Idle";
            if (current != next || (!state.loop && state.normalizedTime >= 1)) ChangeState(next);
        }

        void ChangeState(string name)
        {
            if (!animator.HasState(0, Animator.StringToHash("Base Layer." + name))) return;
            current = name;
            animator.CrossFadeInFixedTime(name, .08f, 0, 0);
        }
    }
}
