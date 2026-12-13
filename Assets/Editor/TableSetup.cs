using System.IO;
using System.Linq;
using Swade;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;


public static class TableSetup
{
    const string Root = "Assets/Table/";
    static T Asset<T>(string name) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(Root + name + ".asset");
        if (existing)
            return existing;
        var created = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(created, Root + name + ".asset");
        return created;
    }
    [MenuItem("SWADE/Обновить каталог моделей")]
    public static void Setup()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        var catalog = Asset<ModelCatalog>("Catalog");
        catalog.models.Clear();
        Directory.CreateDirectory(Root + "Prefabs");
        Directory.CreateDirectory(Root + "Animations");
        Directory.CreateDirectory(Root + "Thumbnails");
        AssetDatabase.Refresh();
        foreach (var path in Directory.GetFiles("Assets/Resources/Models", "*.glb", SearchOption.AllDirectories).OrderBy(v => v))
            AddModel(catalog, path.Replace('\\', '/'));
        EditorUtility.SetDirty(catalog);
        var runtime = Object.FindAnyObjectByType<SessionDataCheck>();
        runtime.catalog = catalog;

        if (!runtime.desk || catalog.models.Count == 0 || !runtime.transparent || !runtime.lit || runtime.frame.Length != 4)
            throw new System.Exception("Проверьте зависимости сцены");
        foreach (var t in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                throw new System.Exception("Missing script " + t.name);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("SWADE SETUP OK");
    }
    static void AddModel(ModelCatalog catalog, string path)
    {
        string key = Path.GetFileNameWithoutExtension(path);
        bool hero = path.Contains("/Characters/");
        string file = Root + "Prefabs/" + key + ".prefab";
        var root = new GameObject(key);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
        if (hero)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
            Debug.Log("SWADE " + key + " clips " + clips.Length + " idle " + clips.Any(c => c.name == "Idle"));
            var animator = model.GetComponentInChildren<Animator>() ?? model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            string controllerPath = Root + "Animations/" + key + ".controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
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
        Object.DestroyImmediate(root);
    }
    static AnimationClip AsClip(this Motion motion) => (AnimationClip)motion;
}
