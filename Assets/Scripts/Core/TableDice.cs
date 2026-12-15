using System;
using System.Collections.Generic;

namespace Swade
{
    // Игрок присылает только типы костей. Ведущий проверяет весь набор до первого броска.
    public static class TableDice
    {
        public const int Capacity = 8;

        public static bool Supported(int sides)
        {
            return sides == 4 || sides == 6 || sides == 8 || sides == 10 ||
                   sides == 12 || sides == 20 || sides == 100;
        }

        public static int Space(int sides)
        {
            if (sides == 100) return 2;
            return 1;
        }

        public static void Roll(World state, string player, int[] selection, Random random)
        {
            Table.Require(selection != null && selection.Length > 0, "Выберите кости");
            int count = 0;
            foreach (int sides in selection)
            {
                Table.Require(Supported(sides), "Такого кубика нет");
                count += Space(sides);
                Table.Require(count <= Capacity, "Слишком много костей");
            }

            int total = 0;
            var details = new List<string>();
            foreach (int sides in selection)
            {
                int value = random.Next(1, sides + 1);
                total += value;
                state.fx.dice.Add(new Face { sides = sides, value = value });
                details.Add("d" + sides + "[" + value + "]");
            }
            state.Log("Кости", player + " • " + string.Join(" + ", details) + " = " + total);
        }

        // D100 хранится как одно число. На лотке 100 показывают пара 00 и 0.
        public static int Tens(int value) => value / 10 % 10;
        public static int Ones(int value) => value % 10;
    }
}
