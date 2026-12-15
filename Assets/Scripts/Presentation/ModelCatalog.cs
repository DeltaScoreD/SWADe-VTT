using UnityEngine;
using System.Collections.Generic;

namespace Swade
{
    [System.Serializable]
    public class Model
    {
        public string key, kind, label;
        public GameObject prefab;
        public Texture2D thumbnail;
    }
    public class ModelCatalog : ScriptableObject
    {
        public List<Model> models = new();
        public Model Find(string kind, string key) => models.Find(m => m.kind == kind && m.key == key);
    }
}
