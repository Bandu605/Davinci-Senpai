// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/DropZone.cs
// Version: betha 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Defines the area where loot should be dropped
/// </summary>
[System.Serializable]
public class DropZone
{
    public Vector3 centerOffset = Vector3.zero;
    public float dropRadius = 2f;
    public bool useCircleDistribution = true;

    public Vector3 GetDropPosition(Transform sourceTransform)
    {
        Vector3 basePosition = sourceTransform.position + centerOffset;

        if (useCircleDistribution)
        {
            Vector2 randomCircle = Random.insideUnitCircle * dropRadius;
            return basePosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }
        else
        {
            Vector3 randomSphere = Random.insideUnitSphere * dropRadius;
            randomSphere.y = 0f; // Keep items on ground level
            return basePosition + randomSphere;
        }
    }
}