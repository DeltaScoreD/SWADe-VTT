#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BoardTextureGenerator
{
    [MenuItem("Tools/Generate Board Texture")]
    static void Generate()
    {
        const int cells = 20;      // клеток по стороне
        const int cellPx = 40;     // пикселей в клетке
        int size = cells * cellPx;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var colA = new Color(0.36f, 0.34f, 0.31f);
        var colB = new Color(0.60f, 0.56f, 0.48f);
        var lineColor = Color.Lerp(colA, new Color(0.08f, 0.07f, 0.06f), 0.75f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // камень: два слоя шума
                float v = Mathf.PerlinNoise(x * 0.012f, y * 0.012f) * 0.6f
                        + Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.4f;
                Color c = Color.Lerp(colA, colB, v);

                // шахматное чередование клеток
                if (((x / cellPx + y / cellPx) & 1) == 0) c *= 0.94f;

                // затемнение к краям поля
                float dx = (x - size / 2f) / (size / 2f);
                float dy = (y - size / 2f) / (size / 2f);
                c *= 1f - 0.3f * Mathf.Clamp01(dx * dx + dy * dy - 0.5f);

                // линии сетки
                if (x % cellPx < 2 || y % cellPx < 2) c = Color.Lerp(c, lineColor, 0.7f);

                tex.SetPixel(x, y, c);
            }
        }

        Directory.CreateDirectory("Assets/Textures");
        File.WriteAllBytes("Assets/Textures/Board.png", tex.EncodeToPNG());
        AssetDatabase.Refresh();
    }
}
#endif