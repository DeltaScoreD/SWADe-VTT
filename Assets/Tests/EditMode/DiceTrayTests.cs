using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Swade.Tests
{
    public class DiceTrayTests
    {
        [Test]
        public void MixedRollUsesServerRandomAndCountsD100Once()
        {
            var world = new World();
            var table = new Table(world, null, new System.Random(24));
            var request = new Command("tray", n: 999, text: "999") { diceSides = new[] { 4, 6, 6, 8, 12, 20, 100 } };
            table.Apply(request, new Player { name = "Аня" });
            Assert.AreEqual(7, world.fx.dice.Count);
            int total = 0;
            var expected = new System.Random(24);
            for (int i = 0; i < request.diceSides.Length; i++)
            {
                Face face = world.fx.dice[i];
                Assert.AreEqual(request.diceSides[i], face.sides);
                Assert.AreEqual(expected.Next(1, face.sides + 1), face.value);
                total += face.value;
            }
            StringAssert.EndsWith(" = " + total, world.log[0].message);
        }

        [Test]
        public void RejectsInvalidSelectionBeforeRolling()
        {
            var world = new World();
            var table = new Table(world, null);
            int[][] invalid = { null, new int[0], new[] { 6, 0 }, new[] { 2 }, new[] { 100, 100, 100, 100, 4 } };
            foreach (int[] selection in invalid)
            {
                var request = new Command("tray") { diceSides = selection };
                Assert.Throws<InvalidMove>(() => table.Apply(request, new Player()));
                Assert.IsEmpty(world.fx.dice);
                Assert.IsEmpty(world.log);
            }
        }

        [Test]
        public void PercentilePairRepresentsEveryNumber()
        {
            for (int value = 1; value <= 100; value++)
            {
                int pair = 10 * TableDice.Tens(value) + TableDice.Ones(value);
                if (pair == 0) pair = 100;
                Assert.AreEqual(value, pair);
            }
        }

        [TestCase("D4", 4)]
        [TestCase("D6", 6)]
        [TestCase("D8", 8)]
        [TestCase("D10_Ones", 10)]
        [TestCase("D10_Percentile", 10)]
        [TestCase("D12", 12)]
        [TestCase("D20", 20)]
        public void ImportedDiceHaveGeometryAndDistinctUpwardFaces(string name, int sides)
        {
            string file = "Assets/PolyhedralDice/" + name + ".gltf";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            Assert.IsNotNull(model, file);
            Mesh mesh = model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
            var renderer = model.GetComponentInChildren<MeshRenderer>(true);
            Assert.AreEqual(2, mesh.subMeshCount);
            Assert.AreEqual(2, renderer.sharedMaterials.Length);
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.IsNotNull(material);
                Assert.IsNotNull(material.mainTexture);
            }

            // Тестовая сборка не ссылается на Assembly-CSharp. Проверяем тот же метод, что вызывает prefab.
            var data = System.Type.GetType("DiceData, Assembly-CSharp");
            var method = data.GetMethod("FaceUp");
            Vector3[] normals = mesh.normals;
            var used = new System.Collections.Generic.List<Vector3>();
            for (int face = 1; face <= sides; face++)
            {
                Quaternion rotation = (Quaternion)method.Invoke(null, new object[] { sides, face });
                Vector3 wanted = Quaternion.Inverse(rotation) * Vector3.up;
                if (sides == 4) wanted = -wanted;
                foreach (Vector3 previous in used)
                    Assert.Less(Vector3.Dot(previous, wanted), .999f, name);
                used.Add(wanted);
                bool found = false;
                foreach (int index in mesh.GetIndices(0))
                    if (Vector3.Dot(wanted, normals[index]) > .9999f) found = true;
                Assert.IsTrue(found, name + " " + face);
            }
        }

        [Test]
        public void SoundClipsAreImported()
        {
            foreach (string file in new[] { "dice-throw-1", "chip-lay-1" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/DiceAudio/" + file + ".ogg");
                Assert.IsNotNull(clip, file);
                Assert.Greater(clip.length, 0);
            }
        }
    }
}
