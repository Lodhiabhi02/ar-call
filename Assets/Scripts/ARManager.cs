using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

/// <summary>
/// Handles AR surface detection and visualization with comprehensive area scanning
/// </summary>
public class ARManager : MonoBehaviour
{
    [Header("AR Components")]
    public ARPlaneManager planeManager;
    public ARRaycastManager raycastManager;
    public Camera arCamera;

    [Header("Surface Visualization")]
    public GameObject dotPrefab; // Small white sphere
    public float dotSize = 0.02f;

    [Header("Scanning Requirements")]
    [Tooltip("Minimum number of planes to detect")]
    public int minPlanesRequired = 3;

    [Tooltip("Minimum total area coverage (square meters)")]
    public float minTotalArea = 1.5f;

    [Tooltip("Time to wait after requirements met (seconds)")]
    public float confirmationDelay = 2f;

    private bool surfacesReady = false;
    private Dictionary<TrackableId, GameObject> planeVisualizations = new Dictionary<TrackableId, GameObject>();
    private float totalDetectedArea = 0f;
    private int validPlanesCount = 0;
    private bool requirementsMet = false;
    private float requirementsMetTime = 0f;

    public static ARManager Instance { get; private set; }

    public bool SurfacesReady => surfacesReady;
    public float ScanProgress => Mathf.Clamp01(totalDetectedArea / minTotalArea);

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
        if (planeManager == null)
        {
            Debug.LogError("ARPlaneManager not assigned!");
            return;
        }

        // Subscribe to plane detection events
        planeManager.planesChanged += OnPlanesChanged;

        Debug.Log("AR Manager started. Scan the entire area - move camera around slowly...");
    }

    private void Update()
    {
        // Check if requirements are met and confirmation delay has passed
        if (requirementsMet && !surfacesReady)
        {
            if (Time.time - requirementsMetTime >= confirmationDelay)
            {
                surfacesReady = true;
                Debug.Log("✓ Area fully scanned! Ready to join call.");

                if (UIManager.Instance != null)
                {
                    UIManager.Instance.OnSurfacesDetected();
                }
            }
        }
    }

    private void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        // Visualize newly detected planes
        foreach (ARPlane plane in args.added)
        {
            VisualizePlane(plane);
        }

        // Update existing planes
        foreach (ARPlane plane in args.updated)
        {
            UpdatePlaneVisualization(plane);
        }

        // Remove destroyed planes
        foreach (ARPlane plane in args.removed)
        {
            RemovePlaneVisualization(plane);
        }

        // Recalculate scanning progress
        CalculateScanningProgress();
    }

    private void CalculateScanningProgress()
    {
        totalDetectedArea = 0f;
        validPlanesCount = 0;

        // Calculate total area from all detected planes
        foreach (var plane in planeManager.trackables)
        {
            if (plane.trackingState == TrackingState.Tracking)
            {
                float area = plane.size.x * plane.size.y;

                // Only count planes with reasonable size (filter out tiny planes)
                if (area > 0.1f) // At least 0.1 square meters
                {
                    totalDetectedArea += area;
                    validPlanesCount++;
                }
            }
        }

        // Update UI with progress
        if (UIManager.Instance != null)
        {
            float progress = ScanProgress * 100f;
            string status = $"Scanning: {progress:F0}% | Planes: {validPlanesCount}/{minPlanesRequired} | Area: {totalDetectedArea:F2}m²";
            UIManager.Instance.UpdateScanningProgress(progress, status);
        }

        // Check if requirements are met
        bool meetsRequirements = validPlanesCount >= minPlanesRequired && totalDetectedArea >= minTotalArea;

        if (meetsRequirements && !requirementsMet)
        {
            requirementsMet = true;
            requirementsMetTime = Time.time;
            Debug.Log($"✓ Scanning requirements met! Confirming... ({confirmationDelay}s)");

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateScanningProgress(100f, "Confirming scan quality...");
            }
        }
        else if (!meetsRequirements && requirementsMet)
        {
            // Requirements no longer met (plane lost tracking)
            requirementsMet = false;
            Debug.Log("⚠ Scan quality decreased. Continue scanning...");
        }
    }

    private void VisualizePlane(ARPlane plane)
    {
        // Create parent object for dots
        GameObject visualization = new GameObject($"PlaneViz_{plane.trackableId}");
        visualization.transform.parent = plane.transform;
        visualization.transform.localPosition = Vector3.zero;
        visualization.transform.localRotation = Quaternion.identity;

        // Store reference
        planeVisualizations[plane.trackableId] = visualization;

        // Create dots on plane boundary
        CreateDotsOnPlane(plane, visualization);
    }

    private void CreateDotsOnPlane(ARPlane plane, GameObject parent)
    {
        // Get plane boundary points
        Vector2[] boundary = plane.boundary.ToArray();

        if (boundary.Length == 0)
            return;

        // Create dots at boundary points
        for (int i = 0; i < boundary.Length; i++)
        {
            Vector3 localPos = new Vector3(boundary[i].x, 0, boundary[i].y);
            GameObject dot = CreateDot(localPos, parent.transform);
        }

        // Add some dots in the center
        GameObject centerDot = CreateDot(Vector3.zero, parent.transform);

        // Add grid dots for larger planes
        float area = plane.size.x * plane.size.y;
        if (area > 0.5f)
        {
            CreateGridDots(plane, parent.transform);
        }
    }

    private void CreateGridDots(ARPlane plane, Transform parent)
    {
        // Create a grid of dots across the plane
        float spacing = 0.3f; // 30cm spacing
        Vector2 size = plane.size;

        for (float x = -size.x / 2; x <= size.x / 2; x += spacing)
        {
            for (float y = -size.y / 2; y <= size.y / 2; y += spacing)
            {
                Vector3 localPos = new Vector3(x, 0, y);
                CreateDot(localPos, parent);
            }
        }
    }

    private GameObject CreateDot(Vector3 localPosition, Transform parent)
    {
        GameObject dot;

        if (dotPrefab != null)
        {
            dot = Instantiate(dotPrefab, parent);
        }
        else
        {
            // Create simple sphere if no prefab assigned
            dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.transform.parent = parent;

            // Make it white and semi-transparent
            Renderer renderer = dot.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = new Color(1, 1, 1, 0.7f);
                renderer.material = mat;
            }
        }

        dot.transform.localPosition = localPosition;
        dot.transform.localScale = Vector3.one * dotSize;
        dot.name = "SurfaceDot";

        return dot;
    }

    private void UpdatePlaneVisualization(ARPlane plane)
    {
        if (planeVisualizations.ContainsKey(plane.trackableId))
        {
            // Clear old dots
            GameObject viz = planeVisualizations[plane.trackableId];
            foreach (Transform child in viz.transform)
            {
                Destroy(child.gameObject);
            }

            // Recreate dots with updated boundary
            CreateDotsOnPlane(plane, viz);
        }
    }

    private void RemovePlaneVisualization(ARPlane plane)
    {
        if (planeVisualizations.ContainsKey(plane.trackableId))
        {
            Destroy(planeVisualizations[plane.trackableId]);
            planeVisualizations.Remove(plane.trackableId);
        }
    }

    /// <summary>
    /// Raycast to detect AR plane at screen position
    /// </summary>
    public bool TryGetARPlaneHit(Vector2 screenPosition, out Vector3 hitPosition)
    {
        hitPosition = Vector3.zero;

        if (raycastManager == null)
            return false;

        List<ARRaycastHit> hits = new List<ARRaycastHit>();

        if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon))
        {
            hitPosition = hits[0].pose.position;
            return true;
        }

        return false;
    }

    private void OnDestroy()
    {
        if (planeManager != null)
        {
            planeManager.planesChanged -= OnPlanesChanged;
        }
    }
}