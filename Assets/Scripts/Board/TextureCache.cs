using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Swade
{
    // Один экземпляр текстуры используется и в библиотеке, и на столе.
    public sealed class TextureCache : MonoBehaviour
    {
        [SerializeField] private SessionDataCheck session;
        private readonly Dictionary<string, Texture2D> textures = new();

        internal Texture2D Get(string key)
        {
            if (textures.TryGetValue(key, out Texture2D cached)) return cached;
            string path = session.Room.files.Image(key);
            if (!File.Exists(path)) return null;

            byte[] bytes = File.ReadAllBytes(path);
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(bytes, true))
            {
                Destroy(texture);
                return null;
            }
            textures.Add(key, texture);
            return texture;
        }

        private void OnDestroy()
        {
            foreach (Texture2D texture in textures.Values) Destroy(texture);
            textures.Clear();
        }
    }
}
