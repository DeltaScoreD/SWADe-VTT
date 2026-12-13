using System.IO;
using System.Linq;
using Swade;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;


public static class TableSetup
{
    const string Root = "Assets/Table/";
    // Импорт добавляет только новые ресурсы. Существующие карточки и файлы принадлежат автору проекта.
    [MenuItem("SWADE/Добавить новые модели")]
    public static void Setup()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ModelCatalog>(Root + "Catalog.asset");
        if (!catalog)
            throw new System.InvalidOperationException("Сначала назначьте каталог Assets/Table/Catalog.asset");

        string[] files = Directory.GetFiles("Assets/Resources/Models", "*.glb", SearchOption.AllDirectories);
        System.Array.Sort(files, System.StringComparer.Ordinal);
        int added = 0;
        foreach (string path in files)
        {
            string source = path.Replace('\\', '/');
            if (!source.Contains("/Characters/") && !source.Contains("/Props/"))
                continue;

            string key = Path.GetFileNameWithoutExtension(path);
            if (catalog.models.Exists(model => model.key == key))
                continue;
            if (HasManualAsset(key))
            {
                Debug.LogWarning($"Модель {key} пропущена. Свяжите существующие файлы в Catalog через Inspector.");
                continue;
            }

            Directory.CreateDirectory(Root + "Prefabs");
            Directory.CreateDirectory(Root + "Animations");
            Directory.CreateDirectory(Root + "Thumbnails");
            AssetDatabase.Refresh();
            var root = new GameObject(key);
            try
            {
                AddModel(catalog, source, root);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
                added++;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
        Debug.Log($"Добавлено моделей: {added}");
    }

    static bool HasManualAsset(string key)
    {
        return File.Exists(Root + "Prefabs/" + key + ".prefab")
            || File.Exists(Root + "Animations/" + key + ".controller")
            || File.Exists(Root + "Thumbnails/" + key + ".png");
    }

    static void AddModel(ModelCatalog catalog, string path, GameObject root)
    {
        string key = Path.GetFileNameWithoutExtension(path);
        bool hero = path.Contains("/Characters/");
        string file = Root + "Prefabs/" + key + ".prefab";
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
        if (hero)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            Debug.Log("SWADE " + key + " clips " + clips.Length + " idle " + clips.Any(c => c.name == "Idle"));
            var animator = model.GetComponentInChildren<Animator>() ?? model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            string controllerPath = Root + "Animations/" + key + ".controller";
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = ctrl.layers[0].stateMachine;
            int index = 0;
            foreach (var name in new[] { "Idle", "Walking_A", "Running_A", "1H_Melee_Attack_Chop", "2H_Melee_Attack_Chop", "2H_Ranged_Shoot", "Spellcast_Shoot", "Block", "Hit_A", "Lie_Down", "Lie_Pose", "Death_A", "Death_A_Pose", "Throw" })
            {
                var clip = clips.FirstOrDefault(c => c.name == name || c.name.EndsWith("|" + name));
                if (!clip)
                {
                    Debug.LogWarning("SWADE missing clip " + key + " " + name);
                    continue;
                }
                var state = machine.states.Select(o => o.state).FirstOrDefault(o => o.name == name) ?? machine.AddState(name, new Vector3(300 + (index % 3) * 260, 30 + index / 3 * 70));
                state.motion = clip;
                if (name == "Idle")
                    machine.defaultState = state;
                index++;
            }
            if (!machine.defaultState)
                throw new System.Exception("Нет Idle " + key);
            animator.runtimeAnimatorController = ctrl;
            machine.defaultState.motion.AsClip().SampleAnimation(animator.gameObject, 0);
        }
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers)
            if (Figure.GearNode(r.transform) != null)
                r.enabled = false;
        var visible = renderers.Where(r => r.enabled).ToArray();
        var bounds = visible.First().bounds;
        foreach (var r in visible)
            bounds.Encapsulate(r.bounds);
        float scale = (hero ? 1.55f : key == "column" ? 2.4f : .95f) / Mathf.Max(.01f, bounds.size.y);
        model.transform.localScale *= scale;
        model.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
        var box = root.AddComponent<BoxCollider>();
        box.center = Vector3.up * bounds.size.y * scale / 2;
        box.size = hero ? new Vector3(.8f, 1.55f, .8f) : bounds.size * scale;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, file);
        if (!prefab)
            throw new System.InvalidOperationException("Не удалось сохранить " + file);
        string thumb = Root + "Thumbnails/" + key + ".png";
        if (!File.Exists(thumb) && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            var preview = new PreviewRenderUtility();
            var copy = Object.Instantiate(root);
            preview.AddSingleGO(copy);
            preview.camera.transform.position = new Vector3(1.8f, 1.5f, 3.6f);
            preview.camera.transform.LookAt(box.center);
            preview.camera.nearClipPlane = .1f;
            preview.camera.farClipPlane = 12;
            preview.camera.orthographic = true;
            preview.camera.orthographicSize = Mathf.Max(.85f, box.size.magnitude * .52f);
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(.22f, .21f, .20f);
            preview.lights[0].transform.rotation = Quaternion.Euler(40, 210, 0);
            preview.lights[0].intensity = 1.7f;
            preview.lights[1].intensity = .8f;
            preview.BeginStaticPreview(new Rect(0, 0, 128, 128));
            preview.Render(true);
            var image = preview.EndStaticPreview();
            File.WriteAllBytes(thumb, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            preview.Cleanup();
            AssetDatabase.ImportAsset(thumb);
        }
        catalog.models.Add(new Model { key = key, label = key.Replace('_', ' '), kind = hero ? "token" : "prop", prefab = prefab, thumbnail = AssetDatabase.LoadAssetAtPath<Texture2D>(thumb) });
    }
    static AnimationClip AsClip(this Motion motion) => (AnimationClip)motion;
}
