using UnityEngine;

/// <summary>Сгенерировано из модели кубиков: для каждого значения - нормаль грани (у D4 - направление вершины) и направление "верха" цифры, в системе Unity.</summary>
public static class DiceData
{
    public static Vector3[] Normals(int sides)
    {
        switch (sides)
        {
            case 4:
                return new[] { new Vector3(0.5774f, 0.5774f, 0.5774f), new Vector3(-0.5774f, 0.5774f, -0.5774f), new Vector3(0.5774f, -0.5774f, -0.5774f), new Vector3(-0.5774f, -0.5774f, 0.5774f) };
            case 6:
                return new[] { new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(1.0f, 0.0f, 0.0f), new Vector3(-0.0f, 0.0f, -1.0f), new Vector3(-0.0f, 0.0f, 1.0f), new Vector3(-1.0f, 0.0f, 0.0f), new Vector3(-0.0f, -1.0f, 0.0f) };
            case 8:
                return new[] { new Vector3(0.5774f, 0.5774f, 0.5774f), new Vector3(-0.5774f, 0.5774f, 0.5774f), new Vector3(-0.5774f, 0.5774f, -0.5774f), new Vector3(0.5774f, 0.5774f, -0.5774f), new Vector3(0.5774f, -0.5774f, 0.5774f), new Vector3(-0.5774f, -0.5774f, 0.5774f), new Vector3(-0.5774f, -0.5774f, -0.5774f), new Vector3(0.5774f, -0.5774f, -0.5774f) };
            case 10:
                return new[] { new Vector3(-0.2496f, 0.589f, 0.7687f), new Vector3(-0.8083f, 0.5888f, 0.0f), new Vector3(-0.2496f, 0.589f, -0.7687f), new Vector3(0.6528f, 0.5925f, -0.472f), new Vector3(0.2496f, -0.589f, 0.7687f), new Vector3(-0.6528f, -0.5925f, 0.472f), new Vector3(-0.6528f, -0.5925f, -0.472f), new Vector3(0.2496f, -0.589f, -0.7687f), new Vector3(0.8083f, -0.5888f, 0.0f), new Vector3(0.6528f, 0.5925f, 0.472f) };
            case 12:
                return new[] { new Vector3(-0.5291f, 0.8486f, 0.0f), new Vector3(0.5291f, 0.8486f, 0.0f), new Vector3(-0.0f, 0.5291f, 0.8486f), new Vector3(-0.0f, 0.5291f, -0.8486f), new Vector3(0.8486f, 0.0f, 0.5291f), new Vector3(-0.8486f, 0.0f, 0.5291f), new Vector3(-0.8486f, 0.0f, -0.5291f), new Vector3(0.8486f, 0.0f, -0.5291f), new Vector3(-0.0f, -0.5291f, 0.8486f), new Vector3(-0.0f, -0.5291f, -0.8486f), new Vector3(0.5291f, -0.8486f, 0.0f), new Vector3(-0.5291f, -0.8486f, 0.0f) };
            case 20:
                return new[] { new Vector3(-0.361f, 0.9326f, 0.0f), new Vector3(0.361f, 0.9326f, 0.0f), new Vector3(0.5774f, 0.5774f, 0.5774f), new Vector3(-0.5774f, 0.5774f, 0.5774f), new Vector3(-0.5774f, 0.5774f, -0.5774f), new Vector3(0.5774f, 0.5774f, -0.5774f), new Vector3(-0.0f, 0.361f, 0.9326f), new Vector3(-0.0f, 0.361f, -0.9326f), new Vector3(0.9326f, 0.0f, 0.361f), new Vector3(-0.9326f, 0.0f, 0.361f), new Vector3(-0.9326f, 0.0f, -0.361f), new Vector3(0.9326f, 0.0f, -0.361f), new Vector3(-0.0f, -0.361f, 0.9326f), new Vector3(-0.0f, -0.361f, -0.9326f), new Vector3(0.5774f, -0.5774f, 0.5774f), new Vector3(-0.5774f, -0.5774f, 0.5774f), new Vector3(-0.5774f, -0.5774f, -0.5774f), new Vector3(0.5774f, -0.5774f, -0.5774f), new Vector3(-0.361f, -0.9326f, 0.0f), new Vector3(0.361f, -0.9326f, 0.0f) };
        }
        return null;
    }

    public static Vector3[] Ups(int sides)
    {
        switch (sides)
        {
            case 4:
                return new[] { new Vector3(-0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, 0.4082f), new Vector3(0.4082f, 0.8165f, -0.4082f), new Vector3(-0.4082f, 0.8165f, 0.4082f) };
            case 6:
                return new[] { new Vector3(-1.0f, -0.0f, 0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 1.0f, -0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-1.0f, 0.0f, 0.0f) };
            case 8:
                return new[] { new Vector3(-0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, 0.4082f), new Vector3(-0.4082f, 0.8165f, 0.4082f), new Vector3(0.4082f, 0.8165f, 0.4082f), new Vector3(-0.4082f, 0.8165f, 0.4082f), new Vector3(-0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, -0.4082f) };
            case 10:
                return new[] { new Vector3(0.1819f, 0.8082f, -0.5602f), new Vector3(0.5888f, 0.8083f, 0.0f), new Vector3(0.1819f, 0.8082f, 0.5602f), new Vector3(-0.4802f, 0.8056f, 0.3472f), new Vector3(0.1819f, 0.8082f, 0.5602f), new Vector3(-0.4802f, 0.8056f, 0.3472f), new Vector3(-0.4802f, 0.8056f, -0.3472f), new Vector3(0.1819f, 0.8082f, -0.5602f), new Vector3(0.5888f, 0.8083f, 0.0f), new Vector3(-0.4802f, 0.8056f, -0.3472f) };
            case 12:
                return new[] { new Vector3(0.8486f, 0.5291f, 0.0f), new Vector3(-0.8486f, 0.5291f, 0.0f), new Vector3(-0.0f, 0.8486f, -0.5291f), new Vector3(-0.0f, 0.8486f, 0.5291f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 1.0f, -0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 0.8486f, 0.5291f), new Vector3(-0.0f, 0.8486f, -0.5291f), new Vector3(0.8486f, 0.5291f, 0.0f), new Vector3(-0.8486f, 0.5291f, 0.0f) };
            case 20:
                return new[] { new Vector3(0.9326f, 0.361f, -0.0f), new Vector3(-0.9326f, 0.361f, 0.0f), new Vector3(-0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, 0.4082f), new Vector3(-0.4082f, 0.8165f, 0.4082f), new Vector3(-0.0f, 0.9326f, -0.361f), new Vector3(-0.0f, 0.9326f, 0.361f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 1.0f, -0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 1.0f, 0.0f), new Vector3(-0.0f, 0.9326f, 0.361f), new Vector3(-0.0f, 0.9326f, -0.361f), new Vector3(0.4082f, 0.8165f, 0.4082f), new Vector3(-0.4082f, 0.8165f, 0.4082f), new Vector3(-0.4082f, 0.8165f, -0.4082f), new Vector3(0.4082f, 0.8165f, -0.4082f), new Vector3(-0.9326f, 0.361f, 0.0f), new Vector3(0.9326f, 0.361f, -0.0f) };
        }
        return null;
    }
}
