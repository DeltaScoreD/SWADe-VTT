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
        private static void CheckListener(SerializedProperty call, string buttonName)
        {
            var target = call.FindPropertyRelative("m_Target").objectReferenceValue;
            string method = call.FindPropertyRelative("m_MethodName").stringValue;
            Assert.IsNotNull(target, buttonName);
            Assert.IsNotEmpty(method, buttonName);
            var mode = (UnityEngine.Events.PersistentListenerMode)call.FindPropertyRelative("m_Mode").intValue;
            System.Type[] parameters = System.Type.EmptyTypes;
            switch (mode)
            {
                case UnityEngine.Events.PersistentListenerMode.Int: parameters = new[] { typeof(int) }; break;
                case UnityEngine.Events.PersistentListenerMode.String: parameters = new[] { typeof(string) }; break;
                case UnityEngine.Events.PersistentListenerMode.Float: parameters = new[] { typeof(float) }; break;
                case UnityEngine.Events.PersistentListenerMode.Bool: parameters = new[] { typeof(bool) }; break;
                case UnityEngine.Events.PersistentListenerMode.Object:
                    var type = call.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName");
                    parameters = new[] { System.Type.GetType(type.stringValue) ?? typeof(Object) };
                    break;
            }
            var handler = UnityEngine.Events.UnityEventBase.GetValidMethodInfo(target, method, parameters);
            Assert.IsNotNull(handler, buttonName + " → " + target.name + "." + method);
        }

        private static void CheckBoardReferences(GameObject[] roots)
        {
            string[] components =
            {
                "SessionDataCheck", "FlyCamera", "BoardPicker", "BoardView", "BoardAppearance", "GridController",
                "TokenSpawner", "TextureCache", "BoardInput", "TokenSelection", "TokenMovement", "TokenRotation",
                "RulerTool", "DrawingTool", "EraserTool", "ToolController",
                "ContextMenuController", "TransformHandles"
            };
            var behaviours = roots.SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            foreach (string type in components)
            {
                var matches = behaviours.Where(item => item && item.GetType().Name == type).ToArray();
                Assert.AreEqual(1, matches.Length, type);
                using var serialized = new SerializedObject(matches[0]);
                var field = serialized.GetIterator();
                while (field.NextVisible(true))
                {
                    if (field.propertyType == SerializedPropertyType.ObjectReference)
                        Assert.IsNotNull(field.objectReferenceValue, type + "." + field.propertyPath);
                }
            }
        }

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
                foreach (string node in new[] { "Toolbar/erase", "Selection", "Asset Dock", "Drawing", "Selection/Имя", "Windows/Initiative", "Windows/Properties" })
                    Assert.IsNotNull(canvas.transform.Find(node), node);
                foreach(string node in new[]{"Windows/CharacterSheet","Windows/Inventory","Windows/Action","Resolve damage","Initiative Strip/Cards/Preview"})
                    Assert.IsNull(canvas.transform.Find(node), node);
                var tools = roots.Single(go => go.name == "Tools").transform.Find("Transform Handles");
                Assert.IsNotNull(tools);
                CheckBoardReferences(roots);
                var activity = canvas.GetComponent("Activity");
                Assert.IsNotNull(activity);
                using var order = new SerializedObject(activity);
                foreach (string field in new[] { "orderTitle", "dealLabel", "deal", "resetOrder", "slots.content", "slots.prefab", "next" })
                    Assert.IsNotNull(order.FindProperty(field).objectReferenceValue, field);
                var row = (Component)order.FindProperty("slots.prefab").objectReferenceValue;
                using var data = new SerializedObject(row);
                Assert.IsNotNull(data.FindProperty("background").objectReferenceValue);
                foreach (string name in new[] { "primary", "secondary" })
                {
                    var button = data.FindProperty(name).objectReferenceValue;
                    using var binding = new SerializedObject(button);
                    var events = binding.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                    Assert.AreEqual(1, events.arraySize, name);
                    CheckListener(events.GetArrayElementAtIndex(0), name);
                }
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
                    for (int index = 0; index < calls.arraySize; index++)
                        CheckListener(calls.GetArrayElementAtIndex(index), button.name);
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
