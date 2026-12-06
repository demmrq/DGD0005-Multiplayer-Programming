using FishNet;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using UnityEngine;
using UnityEngine.InputSystem;

public class NetStatsHud : MonoBehaviour
{
    private const long SimulatedLatency = 150;

    private static NetStatsHud instance;

    private GUIStyle textStyle;
    private Texture2D background;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null)
            return;
        GameObject go = new GameObject("NetStatsHud");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<NetStatsHud>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
        if (background != null)
            Destroy(background);
    }

    private void Update()
    {
        NetworkManager manager = InstanceFinder.NetworkManager;
        if (manager == null || !manager.ClientManager.Started)
            return;
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.f8Key.wasPressedThisFrame)
            return;
        LatencySimulator sim = manager.TransportManager.LatencySimulator;
        if (sim.GetEnabled())
        {
            sim.SetEnabled(false);
        }
        else
        {
            sim.SetLatency(SimulatedLatency);
            sim.SetEnabled(true);
        }
    }

    private void OnGUI()
    {
        NetworkManager manager = InstanceFinder.NetworkManager;
        if (manager == null || !manager.ClientManager.Started)
            return;
        EnsureStyles();

        long rtt = manager.TimeManager != null ? manager.TimeManager.RoundTripTime : 0;
        bool server = manager.ServerManager.Started;
        bool client = manager.ClientManager.Started;
        string role = server && client ? "HOST" : client ? "CLIENT" : "SERVER";
        LatencySimulator sim = manager.TransportManager.LatencySimulator;
        string lag = sim.GetEnabled() ? "SIM LAG: " + sim.GetLatency() + " ms (F8)" : "SIM LAG: OFF";

        Rect area = new Rect(12f, 12f, 270f, 92f);
        GUI.DrawTexture(area, background, ScaleMode.StretchToFill, true);

        textStyle.normal.textColor = rtt < 80 ? new Color(0.4f, 0.95f, 0.5f) : rtt < 160 ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.4f);
        GUI.Label(new Rect(24f, 18f, 250f, 26f), "RTT: " + rtt + " ms", textStyle);
        textStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(24f, 44f, 250f, 26f), "ROLE: " + role, textStyle);
        textStyle.normal.textColor = sim.GetEnabled() ? new Color(1f, 0.85f, 0.3f) : new Color(0.75f, 0.8f, 0.88f);
        GUI.Label(new Rect(24f, 70f, 250f, 26f), lag, textStyle);
    }

    private void EnsureStyles()
    {
        if (textStyle != null)
            return;
        background = new Texture2D(1, 1);
        background.SetPixel(0, 0, new Color(0.04f, 0.05f, 0.08f, 0.82f));
        background.Apply();
        textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 18;
        textStyle.fontStyle = FontStyle.Bold;
    }
}
