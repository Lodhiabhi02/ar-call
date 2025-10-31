using UnityEngine;
using Agora.Rtm;
using System;

/// <summary>
/// Handles Agora RTM 2.x for drawing data synchronization
/// </summary>
public class AgoraRTMManager : MonoBehaviour
{
    [Header("RTM Settings")]
    private string appId = "8eab2a20719a4f3ea082bf78049921b2";
    private string userId;
    private string token = "007eJxTYDDs4TyQfEo8cD2T5zIGlWjeP+ndey7t9Ho2zYajY22OX5YCg0VqYpJRopGBuaFlokmacWqigYVRUpq5hYGJpaWRYZJRUPqvjIZARgbGjv2sQBIMQXwehpLU4pL45IzEvLzUHAYGAKu5ILw="; // Optional token for production
    private string currentChannelName;

    private IRtmClient rtmClient;
    private bool isInitialized = false;
    private bool isLoggedIn = false;

    public static AgoraRTMManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Generate unique user ID
        userId = System.Guid.NewGuid().ToString();
    }

    /// <summary>
    /// Initialize RTM with the same App ID as RTC
    /// </summary>
    /// 
    /// 

    #region init RTM
    public async void Initialize(string agoraAppId)
    {
        if (isInitialized)
            return;

        appId = agoraAppId;

        try
        {
            // Configure RTM
            RtmConfig config = new RtmConfig
            {
                appId = appId,
                userId = userId
            };

            // Create RTM client
            rtmClient = RtmClient.CreateAgoraRtmClient(config);

            if (rtmClient == null)
            {
                Debug.LogError("Failed to create RTM client!");
                return;
            }

            isInitialized = true;

            // Set up event handlers
            rtmClient.OnMessageEvent += OnMessageEvent;
            rtmClient.OnPresenceEvent += OnPresenceEvent;
            rtmClient.OnConnectionStateChanged += OnConnectionStateChanged;

            // Login
            var result = await rtmClient.LoginAsync(token);
            var status = result.Status;

            if (status.Error)
            {
                Debug.LogError($"RTM Login failed: {status.ErrorCode} - {status.Reason}");
                isLoggedIn = false;
            }
            else
            {
                isLoggedIn = true;
                Debug.Log($"✓ RTM Login successful. UserID: {userId}");
            }
        }
        catch (RTMException e)
        {
            Debug.LogError($"RTM Initialization error: {e.Status.ErrorCode} - {e.Status.Reason}");
        }
        catch (Exception e)
        {
            Debug.LogError($"RTM Initialization error: {e.Message}");
        }
    }
    
    #endregion

    /// <summary>
    /// Subscribe to RTM channel (same as RTC channel name)
    /// </summary>
    #region join channel
    public async void JoinChannel(string channelName)
    {
        if (!isInitialized)
        {
            Debug.LogWarning("RTM not initialized yet. Retrying in 1 second...");
            Invoke(nameof(RetryJoinChannel), 1f);
            return;
        }

        if (!isLoggedIn)
        {
            Debug.LogWarning("Not logged in yet. Retrying in 1 second...");
            Invoke(nameof(RetryJoinChannel), 1f);
            return;
        }

        if (!string.IsNullOrEmpty(currentChannelName))
        {
            Debug.Log("Already subscribed to RTM channel");
            return;
        }

        try
        {
            currentChannelName = channelName;

            // Subscribe to the channel
            SubscribeOptions options = new SubscribeOptions
            {
                withMessage = true,
                withPresence = true
            };

            var result = await rtmClient.SubscribeAsync(channelName, options);
            var status = result.Status;
            var response = result.Response;

            if (status.Error)
            {
                Debug.LogError($"Failed to subscribe to RTM channel: {status.ErrorCode} - {status.Reason}");
                currentChannelName = null;
            }
            else
            {
                Debug.Log($"✓ Subscribed to RTM channel: {response.ChannelName}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"RTM Join Channel error: {e.Message}");
            currentChannelName = null;
        }
    }
    #endregion 
    private void RetryJoinChannel()
    {
        if (AgoraManager.Instance != null)
        {
            JoinChannel(AgoraManager.Instance.ChannelName);
        }
    }

    /// <summary>
    /// Unsubscribe from RTM channel
    /// </summary>
   
   #region leave channel
   public void LeaveChannel()
    {
        if (!string.IsNullOrEmpty(currentChannelName) && rtmClient != null)
        {
            LeaveChannelAsync();
        }
    }

    private async void LeaveChannelAsync()
    {
        if (!string.IsNullOrEmpty(currentChannelName) && rtmClient != null)
        {
            try
            {
                var result = await rtmClient.UnsubscribeAsync(currentChannelName);
                var status = result.Status;

                if (status.Error)
                {
                    Debug.LogError($"Failed to unsubscribe: {status.ErrorCode}");
                }
                else
                {
                    Debug.Log("Unsubscribed from RTM channel");
                }

                currentChannelName = null;
            }
            catch (Exception e)
            {
                Debug.LogError($"Leave channel error: {e.Message}");
            }
        }
    }
    #endregion
    /// <summary>
    /// Send drawing data to remote users in the channel
    /// </summary>

    #region send drawing data
    public async void SendDrawingData(string jsonData)
    {
        if (string.IsNullOrEmpty(currentChannelName))
        {
            Debug.LogWarning("Cannot send drawing data - not subscribed to RTM channel");
            return;
        }

        if (!isLoggedIn)
        {
            Debug.LogWarning("Cannot send drawing data - not logged in");
            return;
        }

        try
        {
            PublishOptions options = new PublishOptions
            {
                channelType = RTM_CHANNEL_TYPE.MESSAGE,
                customType = "DrawingData"
            };

            var result = await rtmClient.PublishAsync(currentChannelName, jsonData, options);
            var status = result.Status;

            if (status.Error)
            {
                Debug.LogError($"Failed to send drawing data: {status.ErrorCode} - {status.Reason}");
            }
            // Successful send (no log to reduce spam)
        }
        catch (Exception e)
        {
            Debug.LogError($"Send drawing data error: {e.Message}");
        }
    }
    
    #endregion

    #region RTM Event Handlers

    private void OnConnectionStateChanged(string channelName, RTM_CONNECTION_STATE state, RTM_CONNECTION_CHANGE_REASON reason)
    {
        Debug.Log($"RTM Connection state changed: {state} - Reason: {reason}");

        if (state == RTM_CONNECTION_STATE.CONNECTED)
        {
            Debug.Log("✓ RTM Connected");
        }
        else if (state == RTM_CONNECTION_STATE.DISCONNECTED)
        {
            Debug.LogWarning("RTM Disconnected");
            isLoggedIn = false;
        }
    }

    private void OnPresenceEvent(PresenceEvent eve)
    {
        var channelName = eve.channelName;
        var eventType = eve.type;
        var publisher = eve.publisher;

        switch (eventType)
        {
            case RTM_PRESENCE_EVENT_TYPE.REMOTE_JOIN:
                Debug.Log($"User {publisher} joined channel {channelName}");
                break;

            case RTM_PRESENCE_EVENT_TYPE.REMOTE_LEAVE:
                Debug.Log($"User {publisher} left channel {channelName}");
                break;

            case RTM_PRESENCE_EVENT_TYPE.SNAPSHOT:
                Debug.Log($"Presence snapshot received for channel {channelName}");
                break;
        }
    }

    private void OnMessageEvent(MessageEvent eve)
    {
        var channelName = eve.channelName;
        var publisher = eve.publisher;
        var messageType = eve.messageType;
        var customType = eve.customType;

        // Don't process our own messages
        if (publisher == userId)
            return;

        if (messageType == RTM_MESSAGE_TYPE.STRING)
        {
            var message = eve.message.GetData<string>();

            // Only process drawing data messages
            if (customType == "DrawingData")
            {
                Debug.Log($"Received drawing data from {publisher}");

                // Parse and forward to DrawingManager
                if (DrawingManager.Instance != null)
                {
                    try
                    {
                        DrawingMessage drawMsg = JsonUtility.FromJson<DrawingMessage>(message);
                        DrawingManager.Instance.OnReceiveDrawingData(drawMsg);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Failed to parse drawing message: {e.Message}");
                    }
                }
            }
        }
    }

    #endregion

    private void OnDestroy()
    {
        // Unsubscribe from channel
        LeaveChannel();

        // Logout and dispose
        if (rtmClient != null)
        {
            CleanupRTM();
        }
    }

    private async void CleanupRTM()
    {
        if (rtmClient != null && isLoggedIn)
        {
            try
            {
                await rtmClient.LogoutAsync();
                rtmClient.Dispose();
                Debug.Log("RTM Client disposed");
            }
            catch (Exception e)
            {
                Debug.LogError($"Error disposing RTM: {e.Message}");
            }

            rtmClient = null;
        }
    }
}