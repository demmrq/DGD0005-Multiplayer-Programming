using System;
using FishNet;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Serializable]
    public class LevelEntry
    {
        public string sceneName;
        public string title;
    }

    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject onlinePanel;
    [SerializeField] private GameObject localPanel;
    [SerializeField] private GameObject lobbyPanel;

    [SerializeField] private MenuButton playOnlineButton;
    [SerializeField] private MenuButton localButton;
    [SerializeField] private MenuButton quitButton;

    [SerializeField] private MenuButton hostOnlineButton;
    [SerializeField] private MenuButton joinOnlineButton;
    [SerializeField] private MenuButton onlineBackButton;
    [SerializeField] private PixelInputBox codeInput;

    [SerializeField] private MenuButton hostLocalButton;
    [SerializeField] private MenuButton joinLocalButton;
    [SerializeField] private MenuButton localBackButton;
    [SerializeField] private PixelInputBox addressInput;

    [SerializeField] private PixelText statusText;

    [SerializeField] private PixelText roleText;
    [SerializeField] private PixelText codeLabel;
    [SerializeField] private PixelText codeText;
    [SerializeField] private MenuButton copyButton;
    [SerializeField] private PixelText boltStatus;
    [SerializeField] private PixelText nutStatus;
    [SerializeField] private PixelText selectionText;
    [SerializeField] private PixelText waitingText;
    [SerializeField] private MenuButton startButton;
    [SerializeField] private MenuButton leaveButton;
    [SerializeField] private MenuButton[] levelCards = new MenuButton[0];
    [SerializeField] private PixelText[] levelTags = new PixelText[0];
    [SerializeField] private LevelEntry[] levels = new LevelEntry[0];

    public static string PendingMessage = "";

    private NetworkManager manager;
    private RelayConnector relay;
    private int selectedLevel = -1;
    private float nextBroadcast;
    private float messageUntil;
    private string message = "";
    private bool registered;
    private bool wasConnected;
    private bool dedicatedServer;

    private void Awake()
    {
        EnsureEventSystem();
        Wire(playOnlineButton, () => Show(onlinePanel));
        Wire(localButton, () => Show(localPanel));
        Wire(quitButton, Quit);
        Wire(hostOnlineButton, () => { if (Relay() != null) relay.HostOnline(); });
        Wire(joinOnlineButton, JoinOnline);
        Wire(onlineBackButton, () => Show(mainPanel));
        Wire(hostLocalButton, () => { if (Relay() != null) relay.HostLocal(); });
        Wire(joinLocalButton, JoinLocal);
        Wire(localBackButton, () => Show(mainPanel));
        Wire(copyButton, CopyCode);
        Wire(startButton, StartLevel);
        Wire(leaveButton, Leave);
        if (codeInput != null)
            codeInput.onSubmit.AddListener(JoinOnline);
        if (addressInput != null)
            addressInput.onSubmit.AddListener(JoinLocal);
        for (int i = 0; i < levelCards.Length; i++)
        {
            int index = i;
            Wire(levelCards[i], () => SelectLevel(index));
        }
    }

    private void Start()
    {
        manager = InstanceFinder.NetworkManager;
        Relay();
        if (!string.IsNullOrEmpty(PendingMessage))
        {
            ShowMessage(PendingMessage);
            PendingMessage = "";
        }
        bool connected = manager != null && manager.ClientManager.Started;
        wasConnected = connected;
        Show(connected ? lobbyPanel : mainPanel);
    }

    private void OnDestroy()
    {
        if (registered && manager != null && manager.ClientManager != null)
            manager.ClientManager.UnregisterBroadcast<LobbySelection>(OnSelection);
        registered = false;
    }

    private static void Wire(MenuButton button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private RelayConnector Relay()
    {
        if (manager == null)
            manager = InstanceFinder.NetworkManager;
        if (relay == null && manager != null)
            relay = manager.GetComponent<RelayConnector>();
        if (manager != null && !registered)
        {
            manager.ClientManager.RegisterBroadcast<LobbySelection>(OnSelection);
            registered = true;
        }
        return relay;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            return;
        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        DontDestroyOnLoad(go);
    }

    private void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        onlinePanel.SetActive(panel == onlinePanel);
        localPanel.SetActive(panel == localPanel);
        lobbyPanel.SetActive(panel == lobbyPanel);
        if (panel == onlinePanel && codeInput != null)
            codeInput.Focus();
    }

    private void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + 6f;
    }

    private void JoinOnline()
    {
        if (Relay() == null || codeInput == null)
            return;
        relay.JoinOnline(codeInput.Value);
    }

    private void JoinLocal()
    {
        if (Relay() == null || addressInput == null)
            return;
        relay.JoinLocal(addressInput.Value);
    }

    private void CopyCode()
    {
        if (relay != null && !string.IsNullOrEmpty(relay.JoinCode))
        {
            GUIUtility.systemCopyBuffer = relay.JoinCode;
            ShowMessage("CODE COPIED");
        }
    }

    private void Leave()
    {
        if (relay != null)
            relay.Stop();
        else if (manager != null)
        {
            if (manager.ClientManager.Started)
                manager.ClientManager.StopConnection();
            if (manager.ServerManager.Started)
                manager.ServerManager.StopConnection(true);
        }
        selectedLevel = -1;
        Show(mainPanel);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool IsAvailable(int index)
    {
        if (index < 0 || index >= levels.Length || string.IsNullOrEmpty(levels[index].sceneName))
            return false;
        return Application.CanStreamedLevelBeLoaded(levels[index].sceneName);
    }

    private void SelectLevel(int index)
    {
        if (manager == null || !manager.ServerManager.Started || !IsAvailable(index))
            return;
        selectedLevel = index;
        BroadcastSelection();
    }

    private void BroadcastSelection()
    {
        if (manager == null || !manager.ServerManager.Started)
            return;
        LobbySelection msg = new LobbySelection { Level = selectedLevel };
        foreach (FishNet.Connection.NetworkConnection conn in manager.ServerManager.Clients.Values)
            if (conn != null && conn.IsActive && conn.IsAuthenticated)
                manager.ServerManager.Broadcast(conn, msg);
        nextBroadcast = Time.unscaledTime + 0.5f;
    }

    private void OnSelection(LobbySelection msg, Channel channel)
    {
        if (manager != null && manager.ServerManager.Started)
            return;
        selectedLevel = msg.Level;
        dedicatedServer = msg.Dedicated;
    }

    private void StartLevel()
    {
        if (manager == null || !manager.ServerManager.Started || !IsAvailable(selectedLevel))
            return;
        SceneLoadData data = new SceneLoadData(levels[selectedLevel].sceneName);
        data.ReplaceScenes = ReplaceOption.All;
        manager.SceneManager.LoadGlobalScenes(data);
    }

    private int PlayerCount()
    {
        if (manager == null)
            return 0;
        if (manager.ServerManager.Started)
            return manager.ServerManager.Clients.Count;
        return manager.ClientManager.Clients.Count;
    }

    private static string Dots()
    {
        int n = (int)(Time.unscaledTime * 2.5f) % 4;
        return new string('.', n) + new string(' ', 3 - n);
    }

    private void Update()
    {
        if (manager == null)
            manager = InstanceFinder.NetworkManager;
        if (manager == null)
            return;
        Relay();

        bool connected = manager.ClientManager.Started;
        bool isHost = manager.ServerManager.Started;
        if (connected && !wasConnected)
            Show(lobbyPanel);
        if (!connected && wasConnected)
        {
            if (lobbyPanel.activeSelf)
            {
                Show(mainPanel);
                if (!isHost)
                    ShowMessage(dedicatedServer ? "DISCONNECTED FROM SERVER" : "DISCONNECTED FROM HOST");
            }
            selectedLevel = -1;
            dedicatedServer = false;
        }
        wasConnected = connected;

        bool busy = relay != null && relay.Busy;
        hostOnlineButton.Interactable = !busy && !connected;
        joinOnlineButton.Interactable = !busy && !connected;
        hostLocalButton.Interactable = !busy && !connected;
        joinLocalButton.Interactable = !busy && !connected;

        string status = Time.unscaledTime < messageUntil ? message : relay != null ? relay.Status : "";
        if (status.Length > 44)
            status = status.Substring(0, 44);
        statusText.Text = lobbyPanel.activeSelf ? "" : status.ToUpperInvariant();

        if (!lobbyPanel.activeSelf)
            return;

        if (isHost && selectedLevel < 0)
        {
            for (int i = 0; i < levels.Length; i++)
            {
                if (IsAvailable(i))
                {
                    selectedLevel = i;
                    break;
                }
            }
        }
        if (isHost && Time.unscaledTime >= nextBroadcast)
            BroadcastSelection();

        string code = relay != null ? relay.JoinCode : "";
        bool dedicated = dedicatedServer && !isHost;
        roleText.Text = isHost ? "YOU ARE THE HOST" : dedicated ? "CONNECTED TO SERVER" : "CONNECTED TO HOST";
        codeLabel.Text = dedicated ? "DEDICATED SERVER" : string.IsNullOrEmpty(code) ? "LOCAL GAME" : "JOIN CODE";
        codeText.Text = dedicated ? "ONLINE" : string.IsNullOrEmpty(code) ? "LAN" : code;
        copyButton.gameObject.SetActive(isHost && !string.IsNullOrEmpty(code));

        int count = PlayerCount();
        boltStatus.Text = count >= 1 ? "BOLT  @ READY" : "BOLT  WAITING" + Dots();
        nutStatus.Text = count >= 2 ? "NUT   @ READY" : "NUT   WAITING" + Dots();

        for (int i = 0; i < levelCards.Length; i++)
        {
            bool available = IsAvailable(i);
            levelCards[i].Interactable = isHost && available;
            levelCards[i].Selected = i == selectedLevel && available;
            if (i < levelTags.Length && levelTags[i] != null)
                levelTags[i].Text = available ? "" : "SOON";
        }

        bool validSelection = IsAvailable(selectedLevel);
        startButton.gameObject.SetActive(isHost);
        startButton.Interactable = validSelection;
        waitingText.gameObject.SetActive(!isHost);
        waitingText.Text = (dedicated ? "SERVER STARTING" : "WAITING FOR HOST") + Dots();
        if (validSelection)
            selectionText.Text = (isHost ? "SELECTED\n" : dedicated ? "SERVER PICKED\n" : "HOST PICKED\n") + "LEVEL " + (selectedLevel + 1);
        else
            selectionText.Text = isHost ? "PICK A LEVEL" : "HOST IS CHOOSING";
    }
}
