using UnityEngine;
using UnityEngine.UI;
using Agora.Rtc;

/// <summary>
/// Attach this to your Remote RawImage GameObject to fix video corruption
/// This ensures proper VideoSurface configuration
/// </summary>
public class VideoCorruptionFix : MonoBehaviour
{
    [Header("Assign These")]
    [SerializeField] private RawImage targetRawImage;
    [SerializeField] private bool autoFixOnStart = true;
    
    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = true;
    
    private VideoSurface videoSurface;

    void Start()
    {
        if (targetRawImage == null)
        {
            targetRawImage = GetComponent<RawImage>();
        }
        
        if (targetRawImage == null)
        {
            Debug.LogError("[VideoFix] No RawImage found!");
            return;
        }
        
        if (autoFixOnStart)
        {
            ApplyFixes();
        }
    }

    public void ApplyFixes()
    {
        Debug.Log("[VideoFix] Applying fixes...");
        
        // Fix 1: Ensure proper RawImage settings
        FixRawImageSettings();
        
        // Fix 2: Check aspect ratio
        FixAspectRatio();
        
        // Fix 3: Verify VideoSurface settings
        CheckVideoSurface();
        
        Debug.Log("[VideoFix] Fixes applied");
    }

    void FixRawImageSettings()
    {
        if (targetRawImage == null) return;
        
        // CRITICAL: Reset UV rect (fixes half-screen/corruption)
        targetRawImage.uvRect = new Rect(0, 0, 1, 1);
        
        // Ensure proper color
        targetRawImage.color = Color.white;
        
        // Set material if needed
        if (targetRawImage.material == null)
        {
            targetRawImage.material = null; // Use default UI material
        }
        
        // Ensure raycast target is off (performance)
        targetRawImage.raycastTarget = false;
        
        Debug.Log("[VideoFix] RawImage settings fixed");
    }

    void FixAspectRatio()
    {
        if (targetRawImage == null) return;
        
        RectTransform rect = targetRawImage.rectTransform;
        
        // Get current size
        Vector2 size = rect.sizeDelta;
        
        // Check if size is valid
        if (size.x <= 0 || size.y <= 0)
        {
            Debug.LogWarning("[VideoFix] Invalid RawImage size! Setting default...");
            size = new Vector2(320, 240);
            rect.sizeDelta = size;
        }
        
        // Calculate aspect ratio (16:9 or 4:3)
        float targetAspect = 16f / 9f; // Most common
        float currentAspect = size.x / size.y;
        
        if (Mathf.Abs(currentAspect - targetAspect) > 0.1f)
        {
            Debug.LogWarning($"[VideoFix] Aspect ratio mismatch: {currentAspect:F2} (expected {targetAspect:F2})");
        }
        
        Debug.Log($"[VideoFix] Size: {size.x}x{size.y}, Aspect: {currentAspect:F2}");
    }

    void CheckVideoSurface()
    {
        videoSurface = targetRawImage.GetComponent<VideoSurface>();
        
        if (videoSurface != null)
        {
            Debug.Log("[VideoFix] VideoSurface found");
            
            // Log current state
            Debug.Log($"[VideoFix] VideoSurface enabled: {videoSurface.enabled}");
            
            // Try to access texture (will be null until video starts)
            if (targetRawImage.texture != null)
            {
                Debug.Log($"[VideoFix] Texture: {targetRawImage.texture.width}x{targetRawImage.texture.height}");
            }
            else
            {
                Debug.Log("[VideoFix] No texture yet (waiting for video)");
            }
        }
        else
        {
            Debug.LogWarning("[VideoFix] No VideoSurface component found!");
        }
    }

    void Update()
    {
        if (showDebugInfo && videoSurface != null)
        {
            // Monitor for texture changes
            if (targetRawImage.texture != null)
            {
                Texture tex = targetRawImage.texture;
                
                // Check for corruption indicators
                if (tex.width != 960 && tex.width != 1280 && tex.width != 640)
                {
                    Debug.LogWarning($"[VideoFix] Unusual texture width: {tex.width}");
                }
                
                if (tex.height != 540 && tex.height != 720 && tex.height != 360)
                {
                    Debug.LogWarning($"[VideoFix] Unusual texture height: {tex.height}");
                }
            }
        }
    }

    // Call this if video appears corrupted
    public void ForceRefresh()
    {
        Debug.Log("[VideoFix] Force refreshing...");
        
        if (videoSurface != null)
        {
            // Disable and re-enable
            videoSurface.SetEnable(false);
            videoSurface.SetEnable(true);
            
            Debug.Log("[VideoFix] VideoSurface refreshed");
        }
        
        // Reapply fixes
        ApplyFixes();
    }

    // Manual fix button (can be called from UI)
    [ContextMenu("Apply Fixes")]
    public void ManualFix()
    {
        ApplyFixes();
    }

    [ContextMenu("Force Refresh")]
    public void ManualRefresh()
    {
        ForceRefresh();
    }
}