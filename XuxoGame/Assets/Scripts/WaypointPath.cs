using UnityEngine;

public class WaypointPath : MonoBehaviour
{
    [SerializeField] private Transform[] points;
    [SerializeField] private Color gizmoColor = Color.cyan;
    [SerializeField] private float gizmoPointRadius = 0.15f;

    // Used by the level maps, which create their roads by code.
    public void SetPoints(Vector3[] positions)
    {
        points = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            points[i] = new GameObject("Point" + i).transform;
            points[i].SetParent(transform, false);
            points[i].position = positions[i];
        }
    }

    private void Start()
    {
        if (points == null || points.Length < 2)
        {
            Debug.LogError("WaypointPath: add at least 2 points to the Points list in the Inspector.");
            return;
        }

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
            {
                Debug.LogError("WaypointPath: point " + i + " is empty in the Inspector.");
            }
        }
    }

    public int GetPointCount()
    {
        if (points == null)
        {
            return 0;
        }

        return points.Length;
    }

    public Vector3 GetPointPosition(int index)
    {
        return points[index].position;
    }

    private void OnDrawGizmos()
    {
        if (points == null)
        {
            return;
        }

        Gizmos.color = gizmoColor;

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
            {
                continue;
            }

            Gizmos.DrawSphere(points[i].position, gizmoPointRadius);

            bool hasNextPoint = i + 1 < points.Length && points[i + 1] != null;
            if (hasNextPoint)
            {
                Gizmos.DrawLine(points[i].position, points[i + 1].position);
            }
        }
    }
}
