using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;

namespace Swade
{
    public class Campaigns
    {
        readonly string root;
        public readonly string maps;
        public Campaigns(string path)
        {
            root = Path.Combine(path, "Tables-v2");
            maps = Path.Combine(path, "Maps");
            Directory.CreateDirectory(root);
            Directory.CreateDirectory(maps);
        }
        public static string Hash(byte[] data)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }
        public static string Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));
        public static bool IsKey(string key) => key?.Length == 64 && key.All(Uri.IsHexDigit);
        public string Image(string key)
        {
            Table.Require(IsKey(key), "Неверный идентификатор изображения");
            return Path.Combine(maps, key + ".map");
        }
        public string Import(string file)
        {
            Table.Require(new FileInfo(file).Length <= 12 * 1024 * 1024, "Максимум 12 МБ");
            var data = File.ReadAllBytes(file);
            string key = Hash(data);
            if (!File.Exists(Image(key)))
                Store(key, data);
            return key;
        }
        public void Store(string key, byte[] data)
        {
            Table.Require(Hash(data) == key, "Ошибка контрольной суммы карты");
            File.WriteAllBytes(Image(key), data);
        }
        public string[] List() => Directory.GetFiles(root, "*.json").Select(Path.GetFileNameWithoutExtension).ToArray();
        string PathFor(string name)
        {
            Table.Require(!string.IsNullOrWhiteSpace(name) && name.Length <= 60 && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0, "Недопустимое имя сохранения");
            return Path.Combine(root, name + ".json");
        }
        [Serializable]
        class Save
        {
            public string hash, json;
        }
        public void Write(World s, string name)
        {
            string path = PathFor(name), json = JsonUtility.ToJson(s);
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(new Save { hash = Hash(json), json = json }));
            if (File.Exists(path))
                File.Replace(path + ".tmp", path, path + ".bak");
            else
                File.Move(path + ".tmp", path);
        }
        public World Read(string name)
        {
            var path = PathFor(name);
            Table.Require(new FileInfo(path).Length < 32000000, "Слишком большой файл");
            var save = JsonUtility.FromJson<Save>(File.ReadAllText(path));
            Table.Require(save?.json != null && Hash(save.json) == save.hash, "Повреждённое сохранение");
            var s = JsonUtility.FromJson<World>(save.json);
            Table.Require(s?.version == 2 && s.board != null && s.log != null && s.pieces != null &&
                s.board.cellSize is >= .5f and <= 2 && s.board.surface is >= 0 and <= 2 &&
                s.board.width is >= 6 and <= 100 && s.board.height is >= 6 and <= 100, "Неверный формат стола");
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var p in s.pieces)
            {
                Table.Require(p != null && !string.IsNullOrEmpty(p.id) && ids.Add(p.id), "Повреждён объект");
                if (p.kind == "map") Table.Require(File.Exists(Image(p.asset)), "Отсутствует карта");
            }
            var game = s.battle;
            Table.Require(game?.slots != null && game.deck != null &&
                game.round >= 0 && game.slots.Count <= 54 &&
                game.slots.All(slot => slot != null && s.Piece(slot.pieceId)?.kind == "token") &&
                game.slots.Select(slot => slot.pieceId).Distinct().Count() == game.slots.Count &&
                game.deck.All(i => i is >= 0 and < 54) && game.deck.Distinct().Count() == game.deck.Count,
                "Повреждена очередь");
            if (game.round == 0)
            {
                game.turn = -1;
                Table.Require(game.slots.All(slot => slot.card == -1), "В списке есть лишние карты");
            }
            else
            {
                Table.Require(game.slots.All(slot => slot.card is >= 0 and < 54) &&
                    game.slots.Select(slot => slot.card).Distinct().Count() == game.slots.Count &&
                    (game.Current != null || game.slots.All(slot => slot.done)), "Проверьте карты и ход");
                // Прежние сохранения могли содержать собранную вручную полную колоду.
                foreach (var slot in game.slots) game.deck.Remove(slot.card);
                if (game.slots.Any(slot => slot.card >= 52)) game.jokerDealt = true;
            }
            s.players = new();
            s.fx = new();
            return s;
        }
    }
}
