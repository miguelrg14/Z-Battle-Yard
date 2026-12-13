using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ZBattleYard.Tests.PlayMode
{
    /// <summary>Checks on how the level runs, rather than on what the player can do in it.</summary>
    public class SceneTests
    {
        readonly GameDriver game = new GameDriver();

        [UnityTest]
        public IEnumerator Water_MovesACopyOfItsMesh_WithTheSameNormalsAsRecalculateNormals()
        {
            yield return GameDriver.StartGame(game);

            // LowPolyWater is third-party code in the default assembly: it is found by name
            MeshFilter water = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude)
                .FirstOrDefault(f => f.GetComponent("LowPolyWater") != null);
            Assert.IsNotNull(water, "The level has no LowPolyWater");

            Mesh mesh = water.sharedMesh;
            StringAssert.EndsWith("(waves)", mesh.name,
                "The waves must move a copy: changing the shared mesh rewrote the mesh asset when playing in the Editor");

            Mesh reference = Object.Instantiate(mesh);
            reference.RecalculateNormals();
            Vector3[] expected = reference.normals;
            Vector3[] actual = mesh.normals;
            Object.Destroy(reference);

            Assert.AreEqual(expected.Length, actual.Length);
            int wrong = Enumerable.Range(0, actual.Length).Count(i => Vector3.Dot(expected[i], actual[i]) < 0.999f);
            Assert.AreEqual(0, wrong, "Normals computed per triangle must match RecalculateNormals");
        }
    }
}
