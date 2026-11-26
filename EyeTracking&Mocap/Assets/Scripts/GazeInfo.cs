using System;
using UnityEngine;

public struct GazeInfo
{
    public float timestamp;
    
    public Vector3 leftOrigin;
    public Vector3 leftDirection;

    public Vector3 rightOrigin;
    public Vector3 rightDirection;

    public override string ToString()
    {
        return string.Format("Timestamp: {0}, LeftOrigin: {1}, LeftDirection: {2}, RightOrigin: {3}, RightDirection: {4}", timestamp, leftOrigin.ToString(), leftDirection.ToString(), rightOrigin.ToString(), rightDirection.ToString());
    }
}