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
            root = Path.Combine(path, "Campaigns");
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
            Table.Require(s?.version == 1 && s.board != null && s.damage != null && s.log != null && s.battle != null &&
                s.board.width is >= 6 and <= 100 && s.board.height is >= 6 and <= 100 &&
                s.characters.All(c => c.skills != null && c.bag != null && Character.Attributes.All(n => c.Die(n) >= 4)) &&
                s.pieces.All(p => string.IsNullOrEmpty(p.sheet) || s.Hero(p.sheet) != null) &&
                s.pieces.All(p => p.kind != "map" || File.Exists(Image(p.asset))) &&
                s.pieces.Select(p => p.id).Distinct().Count() == s.pieces.Count &&
                s.characters.Select(c => c.id).Distinct().Count() == s.characters.Count &&
                (s.battle.slots.Count == 0 || s.battle.Current != null) &&
                s.battle.slots.All(v => v.card is >= 0 and < 54 && v.members.All(id => s.Hero(id) != null)) &&
                s.battle.deck.All(i => i is >= 0 and < 54), "Проверьте версию, объекты и файлы карт");
            foreach (var c in s.characters)
                c.track ??= new();
            s.players = new();
            s.fx = new();
            return s;
        }
    }
}
