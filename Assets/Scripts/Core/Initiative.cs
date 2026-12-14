using System;
using System.Collections.Generic;

namespace Swade
{
    // В каждой четвёрке идут трефы, бубны, червы, пики. 52 и 53 — джокеры.
    public static class Initiative
    {
        static readonly string[] ranks = { "2","3","4","5","6","7","8","9","10","J","Q","K","A" };

        public static string Rank(int card) => card >= 52 ? "Joker" : ranks[card / 4];
        public static string Suit(int card) => card >= 52 ? "" : "♣♦♥♠"[card % 4].ToString();
        public static bool Red(int card) => card == 53 || card < 52 && (card % 4 == 1 || card % 4 == 2);

        public static string Label(int card) => (Rank(card) + " " + Suit(card)).TrimEnd();

        public static void Deal(World world, string[] ids, Random random)
        {
            var game = world.battle;
            var next = new List<Slot>();
            if (ids == null || ids.Length == 0)
            {
                foreach (var slot in game.slots) next.Add(new Slot { pieceId = slot.pieceId });
            }
            if (next.Count == 0)
            {
                foreach (var piece in world.pieces)
                    if (piece.kind == "token" && (ids == null || ids.Length == 0 || Array.IndexOf(ids, piece.id) >= 0))
                        next.Add(new Slot { pieceId = piece.id });
            }
            Table.Require(next.Count > 0 && next.Count <= 54, "Выберите от 1 до 54 фигурок");
            if (game.deck.Count < next.Count || game.slots.Exists(s => s.card >= 52))
                Refill(game);
            foreach (var slot in next)
            {
                int index = random.Next(game.deck.Count);
                slot.card = game.deck[index];
                game.deck.RemoveAt(index);
            }
            next.Sort((a, b) => b.card.CompareTo(a.card));
            game.slots = next;
            game.turn = 0;
            game.round++;
            world.Log("Ход", "Раунд " + game.round);
        }

        public static void Refill(Battle game)
        {
            game.deck.Clear();
            for (int i = 0; i < 54; i++) game.deck.Add(i);
        }

        public static void Remove(World world, string id)
        {
            var game = world.battle;
            int index = game.slots.FindIndex(s => s.pieceId == id);
            if (index < 0) return;
            game.slots.RemoveAt(index);
            if (index < game.turn) game.turn--;
            if (game.turn >= game.slots.Count) game.turn = 0;
            if (game.slots.Count == 0) world.battle = new Battle();
        }
    }
}
