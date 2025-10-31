using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Handles AR drawing with 3 colors and synchronization
/// </summary>
public class DrawingManager : MonoBehaviour
{
    [Header("Drawing Settings")]
    public Material lineMaterial;
    public float lineWidth = 0.01f;

    [Header("3 Colors")]
    public Color color1 = Color.red;
    public Color color2 = Color.blue;
    public Color color3 = Color.green;

    private Color currentColor;
    private bool isDrawing = false;
    private LineRenderer currentLine;
    private List<Vector3> currentPoints = new List<Vector3>();
    private string currentLineId;

    // For storing remote user's drawings
    private Dictionary<string, LineRenderer> remoteLines = new Dictionary<string, LineRenderer>();

    public static DrawingManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        currentColor = color1; // Start with first color

        // Create default material if not assigned
        if (lineMaterial == null)
        {
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
        }
    }

    private void Update()
    {
        // Only draw if we're in a call and surfaces are ready
        if (!CanDraw())
            return;

        HandleTouchInput();
    }

    private bool CanDraw()
    {
        if (ARManager.Instance == null || !ARManager.Instance.SurfacesReady)
            return false;

        if (AgoraManager.Instance == null || !AgoraManager.Instance.IsJoined)
            return false;

        return true;
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    StartDrawing(touch.position);
                    break;

                case TouchPhase.Moved:
                    if (isDrawing)
                        ContinueDrawing(touch.position);
                    break;

                case TouchPhase.Ended:
                    EndDrawing();
                    break;
            }
        }

        // For testing in Unity Editor
#if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0))
        {
            StartDrawing(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0) && isDrawing)
        {
            ContinueDrawing(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(0))
        {
            EndDrawing();
        }
#endif
    }

    private void StartDrawing(Vector2 screenPosition)
    {
        // Check if we hit an AR plane
        Vector3 hitPosition;
        if (!ARManager.Instance.TryGetARPlaneHit(screenPosition, out hitPosition))
            return;

        isDrawing = true;
        currentLineId = System.Guid.NewGuid().ToString();
        currentPoints.Clear();

        // Create line renderer
        GameObject lineObj = new GameObject($"Line_{currentLineId}");
        currentLine = lineObj.AddComponent<LineRenderer>();

        currentLine.material = lineMaterial;
        currentLine.startWidth = lineWidth;
        currentLine.endWidth = lineWidth;
        currentLine.startColor = currentColor;
        currentLine.endColor = currentColor;
        currentLine.positionCount = 0;
        currentLine.useWorldSpace = true;

        // Add first point
        AddPoint(hitPosition);

        // Send "start" message to remote user
        SendDrawingMessage(new DrawingMessage
        {
            type = "start",
            lineId = currentLineId,
            colorHex = ColorUtility.ToHtmlStringRGB(currentColor)
        });

        Debug.Log($"Started drawing line {currentLineId} with color {currentColor}");
    }

    private void ContinueDrawing(Vector2 screenPosition)
    {
        Vector3 hitPosition;
        if (!ARManager.Instance.TryGetARPlaneHit(screenPosition, out hitPosition))
            return;

        // Only add point if it's far enough from last point (smooth line)
        if (currentPoints.Count > 0)
        {
            float distance = Vector3.Distance(currentPoints[currentPoints.Count - 1], hitPosition);
            if (distance < 0.01f) // Minimum distance threshold
                return;
        }

        AddPoint(hitPosition);

        // Send point to remote user
        SendDrawingMessage(new DrawingMessage
        {
            type = "point",
            lineId = currentLineId,
            x = hitPosition.x,
            y = hitPosition.y,
            z = hitPosition.z
        });
    }

    private void AddPoint(Vector3 worldPosition)
    {
        currentPoints.Add(worldPosition);
        currentLine.positionCount = currentPoints.Count;
        currentLine.SetPosition(currentPoints.Count - 1, worldPosition);
    }

    private void EndDrawing()
    {
        if (!isDrawing)
            return;

        isDrawing = false;

        // Send "end" message
        SendDrawingMessage(new DrawingMessage
        {
            type = "end",
            lineId = currentLineId
        });

        Debug.Log($"Ended drawing line {currentLineId}");
        currentLine = null;
    }

    /// <summary>
    /// Change drawing color
    /// </summary>
    public void SetColor(int colorIndex)
    {
        switch (colorIndex)
        {
            case 1:
                currentColor = color1;
                break;
            case 2:
                currentColor = color2;
                break;
            case 3:
                currentColor = color3;
                break;
        }

        Debug.Log($"Color changed to: {currentColor}");
    }

    /// <summary>
    /// Clear all drawings
    /// </summary>
    public void ClearAllDrawings()
    {
        // Clear local drawings
        LineRenderer[] allLines = FindObjectsOfType<LineRenderer>();
        foreach (LineRenderer line in allLines)
        {
            Destroy(line.gameObject);
        }

        // Clear remote drawings
        foreach (var remoteLine in remoteLines.Values)
        {
            if (remoteLine != null)
                Destroy(remoteLine.gameObject);
        }
        remoteLines.Clear();

        // Send clear message
        SendDrawingMessage(new DrawingMessage { type = "clear" });

        Debug.Log("All drawings cleared");
    }

    #region Remote Drawing (Receiving)

    /// <summary>
    /// Called when receiving drawing data from remote user
    /// </summary>
    public void OnReceiveDrawingData(DrawingMessage message)
    {
        switch (message.type)
        {
            case "start":
                StartRemoteLine(message);
                break;

            case "point":
                AddRemotePoint(message);
                break;

            case "end":
                EndRemoteLine(message);
                break;

            case "clear":
                ClearRemoteDrawings();
                break;
        }
    }

    private void StartRemoteLine(DrawingMessage msg)
    {
        // Create line renderer for remote user
        GameObject lineObj = new GameObject($"RemoteLine_{msg.lineId}");
        LineRenderer line = lineObj.AddComponent<LineRenderer>();

        line.material = lineMaterial;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;

        Color color;
        ColorUtility.TryParseHtmlString("#" + msg.colorHex, out color);
        line.startColor = color;
        line.endColor = color;
        line.positionCount = 0;
        line.useWorldSpace = true;

        remoteLines[msg.lineId] = line;

        Debug.Log($"Remote user started drawing line {msg.lineId}");
    }

    private void AddRemotePoint(DrawingMessage msg)
    {
        if (!remoteLines.ContainsKey(msg.lineId))
            return;

        LineRenderer line = remoteLines[msg.lineId];
        Vector3 point = new Vector3(msg.x, msg.y, msg.z);

        int count = line.positionCount;
        line.positionCount = count + 1;
        line.SetPosition(count, point);
    }

    private void EndRemoteLine(DrawingMessage msg)
    {
        Debug.Log($"Remote user ended drawing line {msg.lineId}");
    }

    private void ClearRemoteDrawings()
    {
        foreach (var line in remoteLines.Values)
        {
            if (line != null)
                Destroy(line.gameObject);
        }
        remoteLines.Clear();

        Debug.Log("Cleared remote drawings");
    }

    #endregion

    #region Messaging

    private void SendDrawingMessage(DrawingMessage message)
    {
        // Convert to JSON
        string json = JsonUtility.ToJson(message);

        // Send via Agora RTM (we'll add this to AgoraManager)
        if (AgoraRTMManager.Instance != null)
        {
            AgoraRTMManager.Instance.SendDrawingData(json);
        }
    }

    #endregion
}

/// <summary>
/// Drawing data structure for synchronization
/// </summary>
[System.Serializable]
public class DrawingMessage
{
    public string type;      // "start", "point", "end", "clear"
    public string lineId;    // Unique ID for this line
    public string colorHex;  // Color in hex format
    public float x, y, z;    // World position coordinates
}