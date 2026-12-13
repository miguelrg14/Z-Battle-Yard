using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Fits the zombie's head and neck hitboxes to the skinned mesh, instead of the ragdoll wizard's guess.
/// The wizard centres the head capsule on the Head bone, whose pivot is at the base of the skull, so it covered
/// the neck more than the face; it had been scaled up by hand until it reached the shoulders.
/// For each bone it takes the vertices that bone mostly drives, in the bind pose, and fits a Y capsule to them.
/// </summary>
public static class ZombieHitboxFitter
{
    public const string ZombiePrefabPath = "Assets/Art/3D/Enemies/Zombie/ZombieIdle@T-Pose.prefab";
    const string HeadBone = "mixamorig:Head";
    const string NeckBone = "mixamorig:Neck";
    const float MinDominantWeight = 0.5f;

    [MenuItem("Tools/Z-Battle-Yard/Fit Zombie Head And Neck Hitboxes")]
    public static void FitZombieHitboxes()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ZombiePrefabPath);
        try
        {
            Transform head = FindDeep(root.transform, HeadBone);
            Transform neck = FindDeep(root.transform, NeckBone);
            if (head == null || neck == null)
                throw new System.InvalidOperationException("Head or Neck bone not found in " + ZombiePrefabPath);

            SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);

            // Head: keeps its layer (EnemyHead) and its rigidbody, only the shape changes
            CapsuleCollider headCollider = head.GetComponent<CapsuleCollider>();
            if (headCollider == null)
                throw new System.InvalidOperationException("The Head bone has no CapsuleCollider to fit");
            if (!TryBoneBounds(renderers, head, MinDominantWeight, out Bounds headBounds))
                throw new System.InvalidOperationException("No vertex is driven by " + head.name);
            FitCapsule(headCollider, headBounds, "Head");

            // Neck: a new body hitbox. It has no rigidbody of its own, so it belongs to the chest's one and counts as body
            CapsuleCollider neckCollider = neck.GetComponent<CapsuleCollider>();
            if (neckCollider == null)
                neckCollider = neck.gameObject.AddComponent<CapsuleCollider>();
            neck.gameObject.layer = LayerMask.NameToLayer("EnemyBody");
            // The neck shares its vertices with the chest and head, so few (or none) follow it at half weight
            if (!TryBoneBounds(renderers, neck, MinDominantWeight, out Bounds neckBounds) && !TryBoneBounds(renderers, neck, 0.25f, out neckBounds))
                neckBounds = SegmentBounds(neck, head, headCollider.radius * 0.6f);
            FitCapsule(neckCollider, neckBounds, "Neck");

            PrefabUtility.SaveAsPrefabAsset(root, ZombiePrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Bounds, in the bone's local space, of the vertices that bone drives the most.</summary>
    static bool TryBoneBounds(SkinnedMeshRenderer[] renderers, Transform bone, float minWeight, out Bounds bounds)
    {
        var points = new List<Vector3>();
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            Mesh mesh = renderer.sharedMesh;
            if (mesh == null)
                continue;
            int boneIndex = System.Array.IndexOf(renderer.bones, bone);
            if (boneIndex < 0)
                continue;

            Matrix4x4 meshToBone = mesh.bindposes[boneIndex];
            Vector3[] vertices = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            for (int v = 0; v < vertices.Length; v++)
                if (DominantWeight(weights[v], boneIndex) >= minWeight)
                    points.Add(meshToBone.MultiplyPoint3x4(vertices[v]));
        }
        bounds = default;
        if (points.Count == 0)
            return false;

        bounds = new Bounds(points[0], Vector3.zero);
        foreach (Vector3 point in points)
            bounds.Encapsulate(point);
        return true;
    }

    /// <summary>Bounds around the bone segment from <paramref name="bone"/> to <paramref name="child"/>, in the bone's space.</summary>
    static Bounds SegmentBounds(Transform bone, Transform child, float radius)
    {
        Vector3 end = bone.InverseTransformPoint(child.position);
        return new Bounds(end * 0.5f, new Vector3(radius * 2f, end.magnitude, radius * 2f));
    }

    static float DominantWeight(BoneWeight w, int boneIndex)
    {
        if (w.boneIndex0 == boneIndex) return w.weight0;
        if (w.boneIndex1 == boneIndex) return w.weight1;
        if (w.boneIndex2 == boneIndex) return w.weight2;
        if (w.boneIndex3 == boneIndex) return w.weight3;
        return 0f;
    }

    static void FitCapsule(CapsuleCollider capsule, Bounds bounds, string label)
    {
        // Upright capsule: as wide as the average of width and depth, as tall as the vertices it covers
        float radius = (bounds.extents.x + bounds.extents.z) * 0.5f;
        capsule.direction = 1;
        capsule.center = bounds.center;
        capsule.radius = radius;
        capsule.height = Mathf.Max(bounds.size.y, radius * 2f);
        Debug.Log($"[ZombieHitboxFitter] {label}: center {bounds.center:F3}, radius {capsule.radius:F3}, height {capsule.height:F3} (bounds {bounds.size:F3})");
    }

    static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name)
            return parent;
        foreach (Transform child in parent)
        {
            Transform found = FindDeep(child, name);
            if (found != null)
                return found;
        }
        return null;
    }
}
