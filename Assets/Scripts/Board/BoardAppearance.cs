using UnityEngine;

namespace Swade
{
    // Базовый цвет материала, размеры рамки и свет задаются на объектах сцены.
    public sealed class BoardAppearance : MonoBehaviour
    {
        [SerializeField] private Renderer surface;
        [SerializeField] private Light sunlight;
        [SerializeField] private Transform[] edges;
        [SerializeField] private FlyCamera navigation;
        [Header("Оттенки поверхности")]
        [SerializeField] private Color moss = new Color(.52f,.74f,.61f);
        [SerializeField] private Color slate = new Color(.54f,.65f,.84f);
        [SerializeField, Min(.1f), Tooltip("Длина стороны исходного Plane при масштабе 1.")]
        private float planeSize = 10;

        private Material surfaceMaterial;
        private Color originalColor;
        private float baseBrightness;
        private Vector3[] initialScales;
        private Vector3[] initialPositions;
        private Vector2 originalSize;

        private void Awake()
        {
            surfaceMaterial = surface.material;
            originalColor = surfaceMaterial.color;
            baseBrightness = sunlight.intensity;
            Vector3 scale = surface.transform.localScale;
            originalSize = new Vector2(scale.x, scale.z) * planeSize;
            initialScales = new Vector3[edges.Length];
            initialPositions = new Vector3[edges.Length];
            for (int index = 0; index < edges.Length; index++)
            {
                initialScales[index] = edges[index].localScale;
                initialPositions[index] = edges[index].localPosition;
            }
        }

        internal void Apply(Board settings)
        {
            Vector3 scale = surface.transform.localScale;
            scale.x = settings.width / planeSize;
            scale.z = settings.height / planeSize;
            surface.transform.localScale = scale;
            Color color = originalColor;
            if (settings.surface == 1) color = moss;
            if (settings.surface == 2) color = slate;
            surfaceMaterial.color = color;
            sunlight.intensity = baseBrightness * settings.light;
            navigation.Bounds(Mathf.Max(settings.width, settings.height));
            ResizeFrame(settings.width - originalSize.x, settings.height - originalSize.y);
        }

        private void ResizeFrame(float extraWidth, float extraDepth)
        {
            // Вычисляем смещение от исходной рамки, чтобы не накапливать ошибку при повторных изменениях.
            for (int index = 0; index < edges.Length; index++)
            {
                Vector3 position = initialPositions[index];
                Vector3 scale = initialScales[index];
                if (Mathf.Abs(position.x) > Mathf.Abs(position.z))
                {
                    position.x += Mathf.Sign(position.x) * extraWidth / 2;
                    scale.z += extraDepth;
                }
                else
                {
                    position.z += Mathf.Sign(position.z) * extraDepth / 2;
                    scale.x += extraWidth;
                }
                edges[index].localPosition = position;
                edges[index].localScale = scale;
            }
        }

        private void OnDestroy()
        {
            if (surfaceMaterial) Destroy(surfaceMaterial);
        }
    }
}
