using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways]
public class PathManager : MonoBehaviour
{
    [Tooltip("Ordered checkpoint children (CP_001, CP_002 ...)")]
    public Transform pathParent;

    [Tooltip("Optional line renderer to draw the ideal path")]
    public LineRenderer debugLine;

    [Tooltip("Width of debug path")]
    public float debugWidth = 0.08f;

    [HideInInspector]
    public List<Transform> checkpoints = new List<Transform>();

    void OnValidate()
    {
        if (debugLine != null)
        {
            debugLine.startWidth = debugWidth;
            debugLine.endWidth = debugWidth;
        }
    }

    void Update()
    {
        RefreshCheckpoints();
        if (debugLine != null) DrawDebugLine();
    }

    public void RefreshCheckpoints()
    {
        checkpoints.Clear();
        if (pathParent == null) return;
        foreach (Transform child in pathParent)
        {
            checkpoints.Add(child);
        }
    }
    private void DrawDebugLine()
    {
        if (debugLine != null)
{
    debugLine.sortingLayerName = "stroke";
    debugLine.sortingOrder = 3;
    debugLine.positionCount = checkpoints.Count;
    for (int i = 0; i < checkpoints.Count; i++)
        debugLine.SetPosition(i, checkpoints[i].position);
}
    }
    public int Count => checkpoints.Count;
}
