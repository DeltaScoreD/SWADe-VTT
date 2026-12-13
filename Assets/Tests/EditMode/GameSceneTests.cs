using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Swade.Tests
{
    public class GameSceneTests
    {
        [Test]
        public void TableControlsAndHandlesExistBeforePlay()
        {
            const string path = "Assets/Scenes/Game.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool temporary = !scene.isLoaded;
            if (temporary)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var canvas = roots.Single(go => go.name == "Canvas");
                Assert.IsNotNull(canvas.GetComponent<Canvas>());
                Assert.IsNotNull(canvas.GetComponent("GraphicRaycaster"));
                Assert.IsNotNull(roots.Single(go => go.name == "EventSystem").GetComponent("InputSystemUIInputModule"));
                foreach (string node in new[] { "Toolbar/erase", "Selection", "Asset Dock", "Drawing", "Windows/CharacterSheet/Body/Tabs", "Windows/Inventory", "Windows/Properties" })
                    Assert.IsNotNull(canvas.transform.Find(node), node);
                var tools = roots.Single(go => go.name == "Transform Handles");
                foreach (string mode in new[] { "Move", "Rotate" })
                    Assert.AreEqual(3, tools.transform.Find(mode).GetComponentsInChildren<LineRenderer>(true).Length);
                foreach (var t in roots.SelectMany(go => go.GetComponentsInChildren<Transform>(true)))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
                var buttons = canvas.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c.GetType().FullName == "UnityEngine.UI.Button").ToList();
                Assert.IsNotEmpty(buttons);
                foreach (var button in buttons)
                {
                    using var serialized = new SerializedObject(button);
                    var calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                    Assert.IsNotNull(calls, button.name);
                    Assert.Greater(calls.arraySize, 0, button.name);
                    var first = calls.GetArrayElementAtIndex(0);
                    Assert.IsNotNull(first.FindPropertyRelative("m_Target").objectReferenceValue, button.name);
                    Assert.IsNotEmpty(first.FindPropertyRelative("m_MethodName").stringValue, button.name);
                }
            }
            finally
            {
                if (temporary)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
