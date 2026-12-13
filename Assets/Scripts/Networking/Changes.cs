using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Swade
{
    [Serializable]
    public class Changes
    {
        public bool reset;
        public string self, title, board, battle, damage, notice;
        public Effects fx;
        public List<Player> players;
        public List<Character> characters = new();
        public List<Piece> pieces = new();
        public List<Entry> log = new();
        public List<string> removed = new();

        static void Merge<T>(List<T> items, List<T> next, List<string> remove) where T : Entity
        {
            if (remove.Count > 0)
                items.RemoveAll(i => remove.Contains(i.id));
            foreach (var item in next)
            {
                int index = items.FindIndex(x => x.id == item.id);
                if (index < 0)
                    items.Add(item);
                else
                    items[index] = item;
            }
        }
        public void Apply(World world)
        {
            if (!string.IsNullOrEmpty(title))
                world.title = title;
            if (!string.IsNullOrEmpty(board))
                world.board = JsonUtility.FromJson<Board>(board);
            if (!string.IsNullOrEmpty(battle))
                world.battle = JsonUtility.FromJson<Battle>(battle);
            if (!string.IsNullOrEmpty(damage))
                world.damage = JsonUtility.FromJson<Pending>(damage);
            if (players?.Count > 0)
                world.players = players;
            Merge(world.characters, characters, removed);
            Merge(world.pieces, pieces, removed);
            Merge(world.log, log, removed);
            world.fx = fx ?? new Effects();
        }
    }

    // Один публичный набор изменений для всех клиентов. Колода и закрытые записи остаются у ведущего.
    public class Diff
    {
        Dictionary<string, string> previous = new();
        public Changes Take(World s, bool local, bool reset = false)
        {
            if (reset)
                previous.Clear();
            var now = new Dictionary<string, string>();
            var delta = new Changes { reset = reset, fx = reset ? new Effects() : s.fx };
            bool Changed(string key, string json)
            {
                now.Add(key, json);
                return !previous.TryGetValue(key, out var old) || old != json;
            }
            string Field(string key, object data)
            {
                string json = JsonUtility.ToJson(data);
                return Changed(key, json) ? json : null;
            }
            if (Changed("title", s.title))
                delta.title = s.title;
            if (Changed("players", string.Join("|", s.players.Select(p => p.id + p.name))))
                delta.players = s.players;
            delta.board = Field("board", s.board);
            delta.battle = Field("battle", new Battle { slots = s.battle.slots, turn = s.battle.turn, round = s.battle.round, shuffle = s.battle.shuffle });
            delta.damage = Field("damage", s.damage);
            foreach (var c in s.characters)
                if (Field(c.id, c) != null)
                    delta.characters.Add(c);
            foreach (var p in s.pieces)
                if ((local || !p.hidden) && Field(p.id, p) != null)
                    delta.pieces.Add(p);
            foreach (var e in s.log)
                if ((local || !e.secret) && Changed(e.id, ""))
                    delta.log.Add(e);
            foreach (var key in previous.Keys)
                if (!now.ContainsKey(key))
                    delta.removed.Add(key);
            previous = now;
            return delta;
        }
    }
}
