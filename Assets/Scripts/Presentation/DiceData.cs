using UnityEngine;

// Направления цифр на импортированных моделях Polyhedral Dice.
// В prefab используем Mesh без поворота узла glTF. Ось X уже отражена импортёром glTFast.
// Каждая строка массива соответствует значениям 1, 2, ... по порядку.
public static class DiceData
{
    // У D4 читаем верхнюю вершину, у остальных костей — верхнюю грань.
    private static readonly Vector3[] D4 =
    {
        new(1, 1, 1), new(-1, 1, -1), new(1, -1, -1), new(-1, -1, 1)
    };

    private static readonly Vector3[] D6 =
    {
        Vector3.up, Vector3.right, Vector3.back, Vector3.forward, Vector3.left, Vector3.down
    };

    private static readonly Vector3[] D8 =
    {
        new(1, 1, 1), new(-1, 1, 1), new(-1, 1, -1), new(1, 1, -1),
        new(1, -1, 1), new(-1, -1, 1), new(-1, -1, -1), new(1, -1, -1)
    };

    // Десятый элемент — цифра 0 или 00. У обоих D10 одинаковая разметка.
    private static readonly Vector3[] D10 =
    {
        new(-.249f, .5922f, .7664f), new(-.8058f, .5922f, 0),
        new(-.249f, .5922f, -.7664f), new(.6519f, .5922f, -.4736f),
        new(.249f, -.5922f, .7664f), new(-.6519f, -.5922f, .4736f),
        new(-.6519f, -.5922f, -.4736f), new(.249f, -.5922f, -.7664f),
        new(.8058f, -.5922f, 0), new(.6519f, .5922f, .4736f)
    };

    private static readonly Vector3[] D12 =
    {
        new(-.5257f, .8507f, 0), new(.5257f, .8507f, 0),
        new(0, .5257f, .8507f), new(0, .5257f, -.8507f),
        new(.8507f, 0, .5257f), new(-.8507f, 0, .5257f),
        new(-.8507f, 0, -.5257f), new(.8507f, 0, -.5257f),
        new(0, -.5257f, .8507f), new(0, -.5257f, -.8507f),
        new(.5257f, -.8507f, 0), new(-.5257f, -.8507f, 0)
    };

    private static readonly Vector3[] D20 =
    {
        new(-.3568f, .9342f, 0), new(.3568f, .9342f, 0),
        new(1, 1, 1), new(-1, 1, 1), new(-1, 1, -1), new(1, 1, -1),
        new(0, .3568f, .9342f), new(0, .3568f, -.9342f),
        new(.9342f, 0, .3568f), new(-.9342f, 0, .3568f),
        new(-.9342f, 0, -.3568f), new(.9342f, 0, -.3568f),
        new(0, -.3568f, .9342f), new(0, -.3568f, -.9342f),
        new(1, -1, 1), new(-1, -1, 1), new(-1, -1, -1), new(1, -1, -1),
        new(-.3568f, -.9342f, 0), new(.3568f, -.9342f, 0)
    };

    public static Vector3 Direction(int sides, int value)
    {
        if (sides == 10 && value == 0) value = 10;
        int index = value - 1;
        switch (sides)
        {
            case 4: return D4[index];
            case 6: return D6[index];
            case 8: return D8[index];
            case 10: return D10[index];
            case 12: return D12[index];
            case 20: return D20[index];
            default: throw new System.ArgumentException("Неизвестная модель");
        }
    }

    public static Quaternion FaceUp(int sides, int value)
    {
        Vector3 normal = Direction(sides, value);
        Vector3 top = Vector3.up;
        if (sides == 6 && (value == 1 || value == 6)) top = Vector3.back;

        // Совмещаем нормаль с осью Y, а верх цифры с осью Z лотка.
        Quaternion printedFace = Quaternion.LookRotation(normal, top);
        Quaternion tray = Quaternion.LookRotation(Vector3.up, Vector3.forward);
        return tray * Quaternion.Inverse(printedFace);
    }
}
