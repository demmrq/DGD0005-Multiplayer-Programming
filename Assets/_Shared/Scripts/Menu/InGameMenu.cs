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

    private NetworkManager manager;
    private RelayConnector relay;
    private bool open;

    private void Start()
    {
        manager = GetComponent<NetworkManager>();
        relay = GetComponent<RelayConnector>();
        if (manager != null)
            manager.ClientManager.OnClientConnectionState += OnClientState;
        if (resumeButton != null)
            resumeButton.onClick.AddListener(() => open = false);
        if (lobbyButton != null)
            lobbyButton.onClick.AddListener(BackToLobby);
        if (overlay != null)
            overlay.SetActive(false);
    }

    private void OnDestroy()
    {
        if (manager != null && manager.ClientManager != null)
            manager.ClientManager.OnClientConnectionState -= OnClientState;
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
        if (!wasHost)
            MainMenuController.PendingMessage = "DISCONNECTED FROM HOST";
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
            relay.Stop();
        }
        else
        {
            manager.ClientManager.StopConnection();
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
    }
}
