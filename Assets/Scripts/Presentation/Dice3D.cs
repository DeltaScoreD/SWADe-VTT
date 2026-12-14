using System.Collections.Generic;
using Swade;
using UnityEngine;

// Компонент уже есть на GameSystems. Все ссылки назначаются в сцене Game.
public class Dice3D : MonoBehaviour
{
    [Header("Готовые префабы")]
    [SerializeField] private DicePhysics d4;
    [SerializeField] private DicePhysics d6;
    [SerializeField] private DicePhysics d8;
    [SerializeField] private DicePhysics d10;
    [SerializeField] private DicePhysics percentile;
    [SerializeField] private DicePhysics d12;
    [SerializeField] private DicePhysics d20;

    [Header("Лоток")]
    [Tooltip("Места для показа результатов. Первое место слева сверху.")]
    [SerializeField] private Transform[] places;
    [SerializeField, Min(.5f)] private float dropHeight = 1.4f;
    [SerializeField, Min(1)] private float timeout = 4;
    [SerializeField] private AudioSource throwSource;
    [SerializeField] private AudioClip throwSound;

    private readonly List<DicePhysics> dice = new List<DicePhysics>();
    private readonly List<DicePhysics> previewPrefabs = new List<DicePhysics>();
    private bool previewing;
    private bool rolling;
    private float started;

    // Выбранные кости показываем сразу, но результат ещё не определяем.
    public void Preview(List<int> selection)
    {
        var prefabs = new List<DicePhysics>();
        foreach (int sides in selection) AddPrefabs(prefabs, sides);
        Prepare(prefabs);
    }

    public void Roll(List<Face> faces)
    {
        var prefabs = new List<DicePhysics>();
        foreach (Face face in faces)
        {
            if (!TableDice.Supported(face.sides) || face.value < 1 || face.value > face.sides)
            {
                Clear();
                return;
            }
            AddPrefabs(prefabs, face.sides);
        }

        // Если нужные кости уже висят над лотком, используем те же экземпляры.
        if (!Prepare(prefabs)) return;
        int index = 0;
        foreach (Face face in faces)
        {
            if (face.sides == 100)
            {
                dice[index].Throw(places[index].position, 10, TableDice.Tens(face.value));
                index++;
                dice[index].Throw(places[index].position, 10, TableDice.Ones(face.value));
                index++;
            }
            else
            {
                dice[index].Throw(places[index].position, face.sides, face.value);
                index++;
            }
        }

        previewing = false;
        previewPrefabs.Clear();
        if (throwSource && throwSound) throwSource.PlayOneShot(throwSound);
        started = Time.time;
        rolling = true;
    }

    private void AddPrefabs(List<DicePhysics> prefabs, int sides)
    {
        if (sides == 100)
        {
            prefabs.Add(percentile);
            prefabs.Add(d10);
        }
        else prefabs.Add(PrefabFor(sides));
    }

    // Оставляем уже выбранные кости, добавляем новые и удаляем лишние.
    private bool Prepare(List<DicePhysics> prefabs)
    {
        if (prefabs.Count == 0 || places == null || places.Length < prefabs.Count)
        {
            Clear();
            return false;
        }
        for (int i = 0; i < prefabs.Count; i++)
        {
            if (!places[i] || !prefabs[i] || !prefabs[i].Ready())
            {
                Clear();
                Debug.LogWarning("Проверьте точки и префабы в GameSystems → Dice3D.", this);
                return false;
            }
        }

        if (!previewing) Clear();
        int keep = 0;
        while (keep < dice.Count && keep < prefabs.Count &&
               previewPrefabs[keep] == prefabs[keep]) keep++;

        for (int i = dice.Count - 1; i >= keep; i--)
        {
            dice[i].gameObject.SetActive(false);
            Destroy(dice[i].gameObject);
            dice.RemoveAt(i);
            previewPrefabs.RemoveAt(i);
        }
        for (int i = keep; i < prefabs.Count; i++)
        {
            Vector3 start = places[i].position + Vector3.up * dropHeight;
            DicePhysics die = Instantiate(prefabs[i], start, Random.rotation);
            die.Hold();
            dice.Add(die);
            previewPrefabs.Add(prefabs[i]);
        }
        previewing = true;
        return true;
    }

    private DicePhysics PrefabFor(int sides)
    {
        switch (sides)
        {
            case 4: return d4;
            case 6: return d6;
            case 8: return d8;
            case 10: return d10;
            case 12: return d12;
            case 20: return d20;
            default: return null;
        }
    }

    private void Update()
    {
        if (!rolling) return;
        float elapsed = Time.time - started;
        if (elapsed < timeout)
        {
            foreach (DicePhysics die in dice)
                if (!die.Stopped) return;
        }

        foreach (DicePhysics die in dice) die.ShowResult();
        rolling = false;
    }

    public void Clear()
    {
        rolling = false;
        foreach (DicePhysics die in dice)
        {
            if (!die) continue;
            die.gameObject.SetActive(false);
            Destroy(die.gameObject);
        }
        dice.Clear();
        previewPrefabs.Clear();
        previewing = false;
    }
}
