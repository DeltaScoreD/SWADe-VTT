using UnityEngine;

namespace Swade
{
    internal sealed class MapView
    {
        private readonly Transform root;
        private readonly MeshRenderer picture;
        private readonly MaterialPropertyBlock properties = new();

        internal MapView(GameObject instance)
        {
            root = instance.transform;
            picture = instance.GetComponentInChildren<MeshRenderer>();
        }

        internal void Apply(Piece map, Texture2D texture)
        {
            picture.enabled = texture != null;
            if (!texture) return;
            properties.SetTexture("_MainTex", texture);
            properties.SetColor("_Color", new Color(1, 1, 1, map.alpha));
            picture.SetPropertyBlock(properties);
            picture.sortingOrder = map.layer;
            float depth = map.size * texture.height / texture.width;
            root.localScale = new Vector3(map.size, 1, depth);
        }
    }
}
