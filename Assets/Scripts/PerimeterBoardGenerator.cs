using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a 10-cells-per-side perimeter board centered at world origin (0,0,0).
/// Corner blocks are 3x3 (cm), edge blocks are 2x3 (cm) on XZ plane.
/// </summary>
public class PerimeterBoardGenerator : MonoBehaviour
{
    [Header("Board Settings")]
    [Min(2)]
    public int cellsPerSide = 10;

    [Tooltip("3x3 corner block prefab (optional). If null, Cube primitive is used.")]
    public GameObject cornerPrefab;

    [Tooltip("2x3 edge block prefab (optional). If null, Cube primitive is used.")]
    public GameObject edgePrefab;

    [Tooltip("Optional material for auto-created primitive cubes.")]
    public Material defaultMaterial;

    [Header("Units")]
    [Tooltip("1 = centimeters. Use 0.01 if you want 1 Unity unit = 1 meter.")]
    public float unitScale = 1f;

    private const string RootName = "PerimeterBoard";

    [ContextMenu("Rebuild Board")]
    public void RebuildBoard()
    {
        if (cellsPerSide < 2)
        {
            Debug.LogWarning("cellsPerSide must be at least 2.", this);
            return;
        }

        ClearExistingBoard();

        Transform root = new GameObject(RootName).transform;
        root.SetParent(transform, false);

        float cornerSize = 3f * unitScale;
        float edgeLength = 2f * unitScale;
        float edgeDepth = 3f * unitScale;

        int edgeCountPerSide = cellsPerSide - 2;
        float halfBoard = (cornerSize + (edgeLength * edgeCountPerSide) + cornerSize) * 0.5f;

        List<Vector3> topCenters = new List<Vector3>(cellsPerSide);
        List<Vector3> rightCenters = new List<Vector3>(cellsPerSide);
        List<Vector3> bottomCenters = new List<Vector3>(cellsPerSide);
        List<Vector3> leftCenters = new List<Vector3>(cellsPerSide);

        topCenters.Add(new Vector3(-halfBoard + cornerSize * 0.5f, 0f, halfBoard - cornerSize * 0.5f));
        for (int i = 0; i < edgeCountPerSide; i++)
        {
            float x = -halfBoard + cornerSize + (edgeLength * (i + 0.5f));
            topCenters.Add(new Vector3(x, 0f, halfBoard - edgeDepth * 0.5f));
        }
        topCenters.Add(new Vector3(halfBoard - cornerSize * 0.5f, 0f, halfBoard - cornerSize * 0.5f));

        rightCenters.Add(new Vector3(halfBoard - cornerSize * 0.5f, 0f, halfBoard - cornerSize * 0.5f));
        for (int i = 0; i < edgeCountPerSide; i++)
        {
            float z = halfBoard - cornerSize - (edgeLength * (i + 0.5f));
            rightCenters.Add(new Vector3(halfBoard - edgeDepth * 0.5f, 0f, z));
        }
        rightCenters.Add(new Vector3(halfBoard - cornerSize * 0.5f, 0f, -halfBoard + cornerSize * 0.5f));

        bottomCenters.Add(new Vector3(halfBoard - cornerSize * 0.5f, 0f, -halfBoard + cornerSize * 0.5f));
        for (int i = 0; i < edgeCountPerSide; i++)
        {
            float x = halfBoard - cornerSize - (edgeLength * (i + 0.5f));
            bottomCenters.Add(new Vector3(x, 0f, -halfBoard + edgeDepth * 0.5f));
        }
        bottomCenters.Add(new Vector3(-halfBoard + cornerSize * 0.5f, 0f, -halfBoard + cornerSize * 0.5f));

        leftCenters.Add(new Vector3(-halfBoard + cornerSize * 0.5f, 0f, -halfBoard + cornerSize * 0.5f));
        for (int i = 0; i < edgeCountPerSide; i++)
        {
            float z = -halfBoard + cornerSize + (edgeLength * (i + 0.5f));
            leftCenters.Add(new Vector3(-halfBoard + edgeDepth * 0.5f, 0f, z));
        }
        leftCenters.Add(new Vector3(-halfBoard + cornerSize * 0.5f, 0f, halfBoard - cornerSize * 0.5f));

        BuildSide(root, topCenters, Vector3.zero, true, cornerSize, edgeLength, edgeDepth);
        BuildSide(root, rightCenters, new Vector3(0f, 90f, 0f), false, cornerSize, edgeLength, edgeDepth);
        BuildSide(root, bottomCenters, new Vector3(0f, 180f, 0f), true, cornerSize, edgeLength, edgeDepth);
        BuildSide(root, leftCenters, new Vector3(0f, 270f, 0f), false, cornerSize, edgeLength, edgeDepth);
    }

    private void BuildSide(
        Transform root,
        List<Vector3> centers,
        Vector3 euler,
        bool horizontal,
        float cornerSize,
        float edgeLength,
        float edgeDepth)
    {
        if (root == null || centers == null || centers.Count == 0)
        {
            return;
        }

        Quaternion rotation = Quaternion.Euler(euler);

        for (int i = 0; i < centers.Count; i++)
        {
            bool isCorner = i == 0 || i == centers.Count - 1;
            string name = isCorner ? "CornerBlock" : "EdgeBlock";

            Vector3 localScale = isCorner
                ? new Vector3(cornerSize, 1f * unitScale, cornerSize)
                : horizontal
                    ? new Vector3(edgeLength, 1f * unitScale, edgeDepth)
                    : new Vector3(edgeDepth, 1f * unitScale, edgeLength);

            GameObject block = CreateBlock(isCorner, name, localScale, root);
            if (block == null)
            {
                continue;
            }

            block.transform.localPosition = centers[i];
            block.transform.localRotation = rotation;
        }
    }

    private GameObject CreateBlock(bool isCorner, string objectName, Vector3 localScale, Transform parent)
    {
        if (parent == null)
        {
            return null;
        }

        GameObject source = isCorner ? cornerPrefab : edgePrefab;
        GameObject block;

        if (source != null)
        {
            block = Instantiate(source, parent);
            block.name = objectName;
        }
        else
        {
            block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = objectName;
            block.transform.SetParent(parent, false);

            if (defaultMaterial != null)
            {
                Renderer renderer = block.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = defaultMaterial;
                }
            }
        }

        block.transform.localScale = localScale;
        return block;
    }

    private void ClearExistingBoard()
    {
        Transform oldRoot = transform.Find(RootName);
        if (oldRoot == null)
        {
            return;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            DestroyImmediate(oldRoot.gameObject);
            return;
        }
#endif
        Destroy(oldRoot.gameObject);
    }
}
