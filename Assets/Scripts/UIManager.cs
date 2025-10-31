using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Scanning UI")]
    [SerializeField] private GameObject scanningPanel;
    [SerializeField] private TMP_Text scanningStatusText;
    [SerializeField] private Slider scanningProgressBar;
    [SerializeField] private TMP_Text progressPercentText;

    [Header("Main Menu UI")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private TMP_InputField channelNameInput;
    [SerializeField] private Button joinButton;
    [SerializeField] private TMP_Text statusText;

    [Header("Video Call UI")]
    [SerializeField] private GameObject videoCallPanel;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button muteAudioButton;
    [SerializeField] private Button muteVideoButton;
    [SerializeField] private Button switchCameraButton;
    [SerializeField] private TMP_Text connectionStatusText;
    [SerializeField] private TMP_Text remoteUserStatusText;

    [Header("Drawing UI")]
    [SerializeField] private GameObject drawingPanel;
    [SerializeField] private Button color1Button;
    [SerializeField] private Button color2Button;
    [SerializeField] private Button color3Button;
    [SerializeField] private Button clearDrawingButton;
    [SerializeField] private Image currentColorIndicator;

    [Header("Button Icons/Colors")]
    [SerializeField] private Color mutedColor = Color.red;
    [SerializeField] private Color unmutedColor = Color.green;

    private bool isAudioMuted = false;
    private bool isVideoMuted = false;
    private bool surfacesDetected = false;

    public static UIManager Instance { get; private set; }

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
        SetupButtons();
        ShowScanningScreen();
    }

    private void SetupButtons()
    {
        // Main menu
        if (joinButton != null)
            joinButton.onClick.AddListener(OnJoinButtonClicked);

        // Video call
        if (leaveButton != null)
            leaveButton.onClick.AddListener(OnLeaveButtonClicked);

        if (muteAudioButton != null)
            muteAudioButton.onClick.AddListener(OnMuteAudioClicked);

        if (muteVideoButton != null)
            muteVideoButton.onClick.AddListener(OnMuteVideoClicked);

        // if (switchCameraButton != null)
        //     switchCameraButton.onClick.AddListener(OnSwitchCameraClicked);

        // Drawing
        if (color1Button != null)
            color1Button.onClick.AddListener(() => OnColorButtonClicked(1));

        if (color2Button != null)
            color2Button.onClick.AddListener(() => OnColorButtonClicked(2));

        if (color3Button != null)
            color3Button.onClick.AddListener(() => OnColorButtonClicked(3));

        if (clearDrawingButton != null)
            clearDrawingButton.onClick.AddListener(OnClearDrawingClicked);

        // Disable join button initially
        if (joinButton != null)
            joinButton.interactable = false;
    }

    #region Screen Management

    private void ShowScanningScreen()
    {
        SetPanelActive(scanningPanel, true);
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(videoCallPanel, false);
        SetPanelActive(drawingPanel, false);

        UpdateScanningStatus("Move camera slowly to scan the entire area...");
        UpdateScanningProgress(0f, "Starting scan...");
    }

    private void ShowMainMenu()
    {
        SetPanelActive(scanningPanel, false);
        SetPanelActive(mainMenuPanel, true);
        SetPanelActive(videoCallPanel, false);
        SetPanelActive(drawingPanel, false);

        UpdateStatus("✓ Area scanned successfully! Enter channel name to join.");
    }

    private void ShowVideoCall()
    {
        SetPanelActive(scanningPanel, false);
        SetPanelActive(mainMenuPanel, false);
        SetPanelActive(videoCallPanel, true);
        SetPanelActive(drawingPanel, true); // Show drawing controls

        UpdateConnectionStatus("Connected to channel");
        UpdateRemoteUserStatus("Waiting for remote user...");
    }

    private void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
            panel.SetActive(active);
    }

    #endregion

    #region Button Handlers

    private void OnJoinButtonClicked()
    {
        if (!surfacesDetected)
        {
            UpdateStatus("Please wait for area scanning to complete!");
            return;
        }

        string channel = channelNameInput != null ? channelNameInput.text : "test_channel";

        if (string.IsNullOrEmpty(channel))
        {
            UpdateStatus("Please enter a channel name!");
            return;
        }

        if (AgoraManager.Instance != null)
        {
            UpdateStatus("Joining channel...");

            // Join RTC channel
            AgoraManager.Instance.JoinChannel(channel);

            // Initialize and join RTM channel
            if (AgoraRTMManager.Instance != null)
            {
                // Use the App ID from your AgoraManager
                AgoraRTMManager.Instance.Initialize("8eab2a20719a4f3ea082bf78049921b2");
                AgoraRTMManager.Instance.JoinChannel(channel);
            }

            Invoke(nameof(ShowVideoCall), 0.5f);
        }
        else
        {
            UpdateStatus("Agora Manager not found!");
        }
    }

    private void OnLeaveButtonClicked()
    {
        // Leave channels
        if (AgoraManager.Instance != null)
        {
            AgoraManager.Instance.LeaveChannel();
        }

        if (AgoraRTMManager.Instance != null)
        {
            AgoraRTMManager.Instance.LeaveChannel();
        }

        ResetUI();
        ShowMainMenu();
        UpdateStatus("Left the channel");
    }

    private void OnMuteAudioClicked()
    {
        isAudioMuted = !isAudioMuted;

        if (AgoraManager.Instance != null)
        {
            AgoraManager.Instance.MuteLocalAudio(isAudioMuted);
        }

        UpdateMuteAudioButton();
    }

    private void OnMuteVideoClicked()
    {
        isVideoMuted = !isVideoMuted;

        if (AgoraManager.Instance != null)
        {
            AgoraManager.Instance.MuteLocalVideo(isVideoMuted);
        }

        UpdateMuteVideoButton();
    }

    // private void OnSwitchCameraClicked()
    // {
    //     if (AgoraManager.Instance != null)
    //     {
    //         AgoraManager.Instance.SwitchCamera();
    //     }
    // }

    private void OnColorButtonClicked(int colorIndex)
    {
        if (DrawingManager.Instance != null)
        {
            DrawingManager.Instance.SetColor(colorIndex);
            UpdateColorIndicator(colorIndex);
        }
    }

    private void OnClearDrawingClicked()
    {
        if (DrawingManager.Instance != null)
        {
            DrawingManager.Instance.ClearAllDrawings();
        }
    }

    #endregion

    #region UI Updates

    private void UpdateMuteAudioButton()
    {
        if (muteAudioButton != null)
        {
            var colors = muteAudioButton.colors;
            colors.normalColor = isAudioMuted ? mutedColor : unmutedColor;
            muteAudioButton.colors = colors;

            var buttonText = muteAudioButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                buttonText.text = isAudioMuted ? "Unmute Audio" : "Mute Audio";
            }
        }
    }

    private void UpdateMuteVideoButton()
    {
        if (muteVideoButton != null)
        {
            var colors = muteVideoButton.colors;
            colors.normalColor = isVideoMuted ? mutedColor : unmutedColor;
            muteVideoButton.colors = colors;

            var buttonText = muteVideoButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                buttonText.text = isVideoMuted ? "Unmute Video" : "Mute Video";
            }
        }
    }

    private void UpdateColorIndicator(int colorIndex)
    {
        if (currentColorIndicator != null && DrawingManager.Instance != null)
        {
            Color selectedColor = Color.white;

            switch (colorIndex)
            {
                case 1:
                    selectedColor = DrawingManager.Instance.color1;
                    break;
                case 2:
                    selectedColor = DrawingManager.Instance.color2;
                    break;
                case 3:
                    selectedColor = DrawingManager.Instance.color3;
                    break;
            }

            currentColorIndicator.color = selectedColor;
        }
    }

    public void UpdateScanningProgress(float progress, string detailsText)
    {
        // Update progress bar
        if (scanningProgressBar != null)
        {
            scanningProgressBar.value = progress / 100f; // Normalize to 0-1
        }

        // Update percentage text
        if (progressPercentText != null)
        {
            progressPercentText.text = $"{progress:F0}%";
        }

        // Update details text
        if (scanningStatusText != null)
        {
            scanningStatusText.text = detailsText;
        }

        Debug.Log($"Scanning Progress: {progress:F0}% - {detailsText}");
    }

    private void UpdateScanningStatus(string message)
    {
        if (scanningStatusText != null)
        {
            scanningStatusText.text = message;
        }
        Debug.Log($"Scanning Status: {message}");
    }

    private void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log($"Status: {message}");
    }

    private void UpdateConnectionStatus(string message)
    {
        if (connectionStatusText != null)
        {
            connectionStatusText.text = message;
        }
    }

    private void UpdateRemoteUserStatus(string message)
    {
        if (remoteUserStatusText != null)
        {
            remoteUserStatusText.text = message;
        }
    }

    private void ResetUI()
    {
        isAudioMuted = false;
        isVideoMuted = false;
        UpdateMuteAudioButton();
        UpdateMuteVideoButton();
    }

    #endregion

    #region Public Events (Called from other managers)

    /// <summary>
    /// Called when AR surfaces are fully scanned
    /// </summary>
    public void OnSurfacesDetected()
    {
        surfacesDetected = true;
        UpdateScanningStatus("✓ Area Fully Scanned!");
        UpdateScanningProgress(100f, "Scan complete!");

        // Enable join button
        if (joinButton != null)
            joinButton.interactable = true;

        // Show main menu after 1.5 seconds
        Invoke(nameof(ShowMainMenu), 1.5f);
    }

    /// <summary>
    /// Called from AgoraManager when remote user joins
    /// </summary>
    public void OnRemoteUserJoined()
    {
        UpdateRemoteUserStatus("✓ Remote user connected! You can now draw together.");
    }

    /// <summary>
    /// Called from AgoraManager when remote user leaves
    /// </summary>
    public void OnRemoteUserLeft()
    {
        UpdateRemoteUserStatus("Remote user disconnected");
    }

    #endregion
}