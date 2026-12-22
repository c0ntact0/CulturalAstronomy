using UnityEngine;
using UnityEditor;

public static class GeometryInspector
{
    [MenuItem("CulturalAstronomy/Tools/Inspect Selected Geometry")]
    public static void InspectGeometry()
    {
        foreach (GameObject obj in Selection.gameObjects)
        {
            MeshFilter filter = obj.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null)
            {
                Debug.LogWarning($"{obj.name}: No mesh found.");
                continue;
            }

            Bounds bounds = filter.sharedMesh.bounds;

            Vector3 localCenter = bounds.center;

            Vector3 worldCenter =
                obj.transform.TransformPoint(localCenter);

            float horizontalDistance = Mathf.Sqrt(
                worldCenter.x * worldCenter.x +
                worldCenter.z * worldCenter.z
            );

            float azimuth = Mathf.Repeat(
                Mathf.Atan2(-worldCenter.z, worldCenter.x)
                * Mathf.Rad2Deg,
                360f
            );

            Debug.Log(
                $"{obj.name}\n" +
                $"  Transform Position: {obj.transform.position:F6}\n" +
                $"  Local Mesh Center: {localCenter:F6}\n" +
                $"  World Mesh Center: {worldCenter:F6}\n" +
                $"  Horizontal Distance: {horizontalDistance:F6} m\n" +
                $"  Azimuth: {azimuth:F6}°",
                obj
            );
        }
    }
}