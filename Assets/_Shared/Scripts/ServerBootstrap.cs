using System;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using FishNet.Transporting.UTP;
using UnityEngine;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

public class ServerBootstrap : MonoBehaviour
{
    private const string MenuScene = "MainMenu";
    private const string FirstLevel = "Level 1";
    private const ushort DefaultPort = 7770;
    private const float StartDelay = 2f;
    private const float EmptyDelay = 3f;

    private NetworkManager manager;
    private ushort port = DefaultPort;
    private bool started;
    private float playersSince = -1f;
    private float emptySince = -1f;
    private float nextBroadcast;
    private bool loadRequested;
    private string joinAddress;
    private int parentPid;
    private float nextParentCheck;

    public static bool IsDedicated
    {
        get
        {
#if UNITY_SERVER
            return true;
#else
            return HasArg("-server");
#endif
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        string join = ArgValue("-connect");
        if (!IsDedicated && string.IsNullOrEmpty(join))
            return;
        GameObject go = new GameObject("ServerBootstrap");
        DontDestroyOnLoad(go);
        ServerBootstrap boot = go.AddComponent<ServerBootstrap>();
        if (!IsDedicated)
            boot.joinAddress = join;
    }

    private static bool HasArg(string name)
    {
        foreach (string arg in Environment.GetCommandLineArgs())
            if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private static string ArgValue(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }

    private void Awake()
    {
        if (IsDedicated)
        {
            Application.targetFrameRate = 60;
            AudioListener.pause = true;
            AudioListener.volume = 0f;
        }
        ushort parsed;
        if (ushort.TryParse(ArgValue("-port"), out parsed))
            port = parsed;
        int pid;
        if (int.TryParse(ArgValue("-parentpid"), out pid))
            parentPid = pid;
    }

    private void Update()
    {
        if (!string.IsNullOrEmpty(joinAddress))
        {
            TryJoin();
            return;
        }
        if (!started)
        {
            TryStart();
            return;
        }
        if (parentPid > 0 && Time.unscaledTime >= nextParentCheck)
        {
            nextParentCheck = Time.unscaledTime + 1f;
            if (!ParentAlive())
            {
                Debug.Log("[Server] Console closed, shutting down");
                manager.ServerManager.StopConnection(true);
                Application.Quit();
                return;
            }
        }
        if (!manager.ServerManager.Started)
            return;

        int players = PlayerCount();
        bool inMenu = UnitySceneManager.GetActiveScene().name == MenuScene;
        if (Time.unscaledTime >= nextBroadcast)
            BroadcastLobby();
        if (inMenu)
        {
            emptySince = -1f;
            if (players == 0)
            {
                playersSince = -1f;
                loadRequested = false;
                return;
            }
            if (playersSince < 0f)
                playersSince = Time.unscaledTime;
            if (!loadRequested && Time.unscaledTime - playersSince >= StartDelay)
            {
                loadRequested = true;
                Debug.Log("[Server] Loading " + FirstLevel + " for " + players + " player(s)");
                Load(FirstLevel);
            }
            return;
        }

        playersSince = -1f;
        loadRequested = false;
        if (players > 0)
        {
            emptySince = -1f;
            return;
        }
        if (emptySince < 0f)
            emptySince = Time.unscaledTime;
        if (Time.unscaledTime - emptySince >= EmptyDelay)
        {
            emptySince = -1f;
            Debug.Log("[Server] All players left, back to the lobby");
            Load(MenuScene);
        }
    }

    private bool ParentAlive()
    {
        try
        {
            return !System.Diagnostics.Process.GetProcessById(parentPid).HasExited;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void TryJoin()
    {
        NetworkManager nm = InstanceFinder.NetworkManager;
        RelayConnector relay = nm != null ? nm.GetComponent<RelayConnector>() : null;
        if (relay == null)
            return;
        Debug.Log("Auto joining " + joinAddress);
        relay.JoinLocal(joinAddress);
        joinAddress = null;
        enabled = false;
    }

    private void TryStart()
    {
        manager = InstanceFinder.NetworkManager;
        if (manager == null)
            return;
        UnityTransport transport = manager.GetComponent<UnityTransport>();
        if (transport == null)
        {
            Debug.LogError("[Server] No UnityTransport on the NetworkManager");
            enabled = false;
            return;
        }
        started = true;
        transport.SetConnectionData("0.0.0.0", port, "0.0.0.0");
        manager.ServerManager.OnRemoteConnectionState += OnRemoteState;
        manager.ServerManager.StartConnection();
        Debug.Log("[Server] Dedicated server started on port " + port);
    }

    private void OnDestroy()
    {
        if (manager != null && manager.ServerManager != null)
            manager.ServerManager.OnRemoteConnectionState -= OnRemoteState;
    }

    private void OnRemoteState(NetworkConnection conn, RemoteConnectionStateArgs args)
    {
        string address = conn.GetAddress();
        if (args.ConnectionState == RemoteConnectionState.Started)
            Debug.Log("[Server] Client " + conn.ClientId + " connected from " + address);
        else if (args.ConnectionState == RemoteConnectionState.Stopped)
            Debug.Log("[Server] Client " + conn.ClientId + " disconnected");
    }

    private int PlayerCount()
    {
        int count = 0;
        foreach (NetworkConnection conn in manager.ServerManager.Clients.Values)
            if (conn != null && conn.IsActive && conn.IsAuthenticated)
                count++;
        return count;
    }

    private void BroadcastLobby()
    {
        nextBroadcast = Time.unscaledTime + 0.5f;
        LobbySelection msg = new LobbySelection { Level = 0, Dedicated = true };
        foreach (NetworkConnection conn in manager.ServerManager.Clients.Values)
            if (conn != null && conn.IsActive && conn.IsAuthenticated)
                manager.ServerManager.Broadcast(conn, msg);
    }

    private void Load(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("[Server] Scene not in build: " + scene);
            return;
        }
        SceneLoadData data = new SceneLoadData(scene);
        data.ReplaceScenes = ReplaceOption.All;
        manager.SceneManager.LoadGlobalScenes(data);
    }
}
