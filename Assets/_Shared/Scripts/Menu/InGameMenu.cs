using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

public class InGameMenu : MonoBehaviour
{
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private GameObject root;
    [SerializeField] private GameObject overlay;
    [SerializeField] private PixelText hintText;
    [SerializeField] private PixelText codeText;
    [SerializeField] private PixelText infoText;
    [SerializeField] private MenuButton resumeButton;
    [SerializeField] private MenuButton lobbyButton;
    [SerializeField] private MenuButton mainMenuButton;
    [SerializeField] private MenuButton musicDownButton;
    [SerializeField] private MenuButton musicUpButton;
    [SerializeField] private MenuButton sfxDownButton;
    [SerializeField] private MenuButton sfxUpButton;
    [SerializeField] private PixelText musicValueText;
    [SerializeField] private PixelText sfxValueText;
    [SerializeField] private float volumeStep = 0.1f;

    private NetworkManager manager;
    private RelayConnector relay;
    private bool open;
    private bool leaving;

    private void Start()
    {
        manager = GetComponent<NetworkManager>();
        relay = GetComponent<RelayConnector>();
        if (manager != null)
        {
            manager.ClientManager.OnClientConnectionState += OnClientState;
            manager.ClientManager.RegisterBroadcast<LobbySelection>(OnLobby);
        }
        if (resumeButton != null)
            resumeButton.onClick.AddListener(() => open = false);
        if (lobbyButton != null)
            lobbyButton.onClick.AddListener(BackToLobby);
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(LeaveToMainMenu);
        if (musicDownButton != null)
            musicDownButton.onClick.AddListener(() => GameAudio.MusicVolume = Step(GameAudio.MusicVolume, -volumeStep));
        if (musicUpButton != null)
            musicUpButton.onClick.AddListener(() => GameAudio.MusicVolume = Step(GameAudio.MusicVolume, volumeStep));
        if (sfxDownButton != null)
            sfxDownButton.onClick.AddListener(() => GameAudio.SfxVolume = Step(GameAudio.SfxVolume, -volumeStep));
        if (sfxUpButton != null)
            sfxUpButton.onClick.AddListener(() => GameAudio.SfxVolume = Step(GameAudio.SfxVolume, volumeStep));
        if (overlay != null)
            overlay.SetActive(false);
    }

    private void OnDestroy()
    {
        if (manager != null && manager.ClientManager != null)
        {
            manager.ClientManager.OnClientConnectionState -= OnClientState;
            manager.ClientManager.UnregisterBroadcast<LobbySelection>(OnLobby);
        }
    }

    private void OnLobby(LobbySelection msg, Channel channel)
    {
        LobbySelection.ServerIsDedicated = msg.Dedicated;
    }

    private bool InMenu()
    {
        return UnitySceneManager.GetActiveScene().name == menuScene;
    }

    private void OnClientState(ClientConnectionStateArgs args)
    {
        if (args.ConnectionState != LocalConnectionState.Stopped || InMenu())
            return;
        open = false;
        bool wasHost = manager != null && manager.ServerManager.Started;
        if (!wasHost && !leaving)
            MainMenuController.PendingMessage = LobbySelection.ServerIsDedicated ? "DISCONNECTED FROM SERVER" : "DISCONNECTED FROM HOST";
        leaving = false;
        LobbySelection.ServerIsDedicated = false;
        if (Application.CanStreamedLevelBeLoaded(menuScene))
            UnitySceneManager.LoadScene(menuScene);
    }

    private void BackToLobby()
    {
        open = false;
        if (manager == null)
            return;
        if (manager.ServerManager.Started)
        {
            SceneLoadData data = new SceneLoadData(menuScene);
            data.ReplaceScenes = ReplaceOption.All;
            manager.SceneManager.LoadGlobalScenes(data);
        }
        else if (relay != null)
        {
            leaving = true;
            relay.Stop();
        }
        else
        {
            leaving = true;
            manager.ClientManager.StopConnection();
        }
    }

    private static float Step(float value, float delta)
    {
        return Mathf.Clamp01(Mathf.Round((value + delta) * 10f) / 10f);
    }

    private void LeaveToMainMenu()
    {
        open = false;
        if (manager == null)
            return;
        leaving = true;
        bool wasHost = manager.ServerManager.Started;
        if (relay != null)
            relay.Stop();
        else
        {
            if (manager.ClientManager.Started)
                manager.ClientManager.StopConnection();
            if (wasHost)
                manager.ServerManager.StopConnection(true);
        }
    }

    private void Update()
    {
        if (root == null)
            return;
        bool inMenu = InMenu();
        bool connected = manager != null && manager.ClientManager.Started;
        bool show = !inMenu && connected;
        if (root.activeSelf != show)
            root.SetActive(show);
        if (!show)
        {
            open = false;
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            open = !open;
        if (open && EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }
        if (overlay != null && overlay.activeSelf != open)
            overlay.SetActive(open);
        if (hintText != null)
            hintText.gameObject.SetActive(!open);
        if (!open)
            return;

        bool isHost = manager.ServerManager.Started;
        string code = relay != null ? relay.JoinCode : "";
        if (codeText != null)
            codeText.Text = isHost && !string.IsNullOrEmpty(code) ? "JOIN CODE  " + code : "";
        if (infoText != null)
            infoText.Text = isHost ? "LOBBY TAKES BOTH PLAYERS BACK" : "LEAVING ENDS YOUR SESSION";
        if (lobbyButton != null && lobbyButton.Label != null)
            lobbyButton.Label.Text = isHost ? "BACK TO LOBBY" : "LEAVE GAME";
        if (musicValueText != null)
            musicValueText.Text = Mathf.RoundToInt(GameAudio.MusicVolume * 100f) + "%";
        if (sfxValueText != null)
            sfxValueText.Text = Mathf.RoundToInt(GameAudio.SfxVolume * 100f) + "%";
    }
}
