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

        public static string Label(int card) => card < 0 ? "—" : Rank(card) + Suit(card);

        public static void Add(World world, string[] ids, Random random)
        {
            Table.Require(ids != null && ids.Length > 0, "Выберите фигурку на столе");
            var game = world.battle;
            var added = new List<Slot>();
            foreach (var piece in world.pieces)
            {
                if (piece.kind != "token" || Array.IndexOf(ids, piece.id) < 0) continue;
                if (!game.slots.Exists(s => s.pieceId == piece.id))
                    added.Add(new Slot { pieceId = piece.id });
            }
            Table.Require(added.Count > 0, "Выберите фигурку, которой ещё нет в списке");
            Table.Require(game.slots.Count + added.Count <= 54, "В колоде 54 карты");
            var current = game.Current;
            if (game.round > 0)
            {
                // При пополнении колоды посреди раунда не возвращаем карты, лежащие на столе.
                if (game.deck.Count < added.Count)
                {
                    Refill(game);
                    foreach (var slot in game.slots) game.deck.Remove(slot.card);
                }
                foreach (var slot in added) Draw(game, slot, random);
            }
            game.slots.AddRange(added);
            if (game.round == 0) return;
            game.slots.Sort((a, b) => b.card.CompareTo(a.card));
            game.turn = current == null ? Pending(game) : game.slots.IndexOf(current);
        }

        public static void Deal(World world, string[] ids, Random random)
        {
            var game = world.battle;
            if (game.slots.Count == 0)
            {
                // Быстрая раздача из прежних команд поддерживает выбор или весь стол.
                if (ids == null || ids.Length == 0)
                    ids = world.pieces.ConvertAll(p => p.id).ToArray();
                Add(world, ids, random);
            }
            if (game.deck.Count < game.slots.Count || game.jokerDealt)
                Refill(game);

            game.jokerDealt = false;
            foreach (var slot in game.slots) Draw(game, slot, random);
            game.slots.Sort((a, b) => b.card.CompareTo(a.card));
            game.turn = Pending(game);
            game.round++;
            world.Log("Ход", "Раунд " + game.round);
        }

        static void Draw(Battle game, Slot slot, Random random)
        {
            int index = random.Next(game.deck.Count);
            slot.card = game.deck[index];
            game.deck.RemoveAt(index);
            slot.done = false;
            if (slot.card >= 52) game.jokerDealt = true;
        }

        static void Refill(Battle game)
        {
            game.deck.Clear();
            for (int i = 0; i < 54; i++) game.deck.Add(i);
        }

        // Джокеры остаются вверху списка. Ведущий может дать им ход в любой момент.
        static int Pending(Battle game)
        {
            int normal = game.slots.FindIndex(s => !s.done && s.card < 52);
            return normal >= 0 ? normal : game.slots.FindIndex(s => !s.done);
        }

        public static void Next(World world, Random random)
        {
            var game = world.battle;
            game.Current.done = true;
            game.turn = Pending(game);
            if (game.turn < 0) Deal(world, null, random);
        }

        public static void Remove(World world, string id)
        {
            var game = world.battle;
            var current = game.Current;
            if (game.slots.RemoveAll(s => s.pieceId == id) == 0) return;
            if (game.slots.Count == 0) world.battle = new Battle();
            else if (current != null)
                game.turn = current.pieceId == id ? Pending(game) : game.slots.IndexOf(current);
        }
    }
}
