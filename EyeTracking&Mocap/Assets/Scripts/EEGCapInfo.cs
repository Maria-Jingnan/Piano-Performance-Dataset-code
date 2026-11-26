using System;
using UnityEngine;

public struct GlassesOrientationInfo
{
    public float timestamp;
    public Vector3 position;
    public Quaternion rotation;

    public override string ToString()
    {
        return string.Format("Timestamp: {0}, Position: {1}, Rotation: {2}", timestamp, position.ToString(), rotation.ToString());
    }
}