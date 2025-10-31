using UnityEngine;
using System;

/// <summary>
/// Serializable class to hold a single point of drawing data.
/// This will be sent over Agora RTM.
/// </summary>
[Serializable]
public class DrawingData
{
    // A unique ID for the line segment this point belongs to.
    public string lineId;

    // Position of the drawing point in world space.
    public float pX;
    public float pY;
    public float pZ;

    // Color of the line.
    public float r;
    public float g;
    public float b;
    public float a;

    // A flag to indicate the start of a new line segment
    public bool isStart;

    // The unique ID of the user who drew this point.
    public string publisherId;

    public DrawingData(string lineId, Vector3 position, Color color, bool isStart, string publisherId)
    {
        this.lineId = lineId;
        pX = position.x;
        pY = position.y;
        pZ = position.z;
        r = color.r;
        g = color.g;
        b = color.b;
        a = color.a;
        this.isStart = isStart;
        this.publisherId = publisherId;
    }

    public Vector3 GetPosition() => new Vector3(pX, pY, pZ);
    public Color GetColor() => new Color(r, g, b, a);
}