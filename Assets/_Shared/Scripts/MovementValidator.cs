using FishNet.Component.Transforming;
using FishNet.Connection;
using FishNet.Managing.Timing;
using FishNet.Object;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
public class MovementValidator : NetworkBehaviour
{
    [SerializeField] private float maxHorizontalSpeed = 9f;
    [SerializeField] private float maxRiseSpeed = 16f;
    [SerializeField] private float maxFallSpeed = 60f;
    [SerializeField] private float tolerance = 1.5f;
    [SerializeField] private float window = 0.25f;
    [SerializeField] private float maxPacketGap = 0.25f;
    [SerializeField] private float respawnGrace = 1f;
    [SerializeField] private float spawnGrace = 2f;
    [SerializeField] private float correctionGrace = 0.75f;
    [SerializeField] private float reportCooldown = 2f;
    [SerializeField] private float respawnRadius = 2.5f;
    [SerializeField] private float snapInterval = 0.5f;
    [SerializeField] private float testCheatDistance = 8f;
    [SerializeField] private float messageDuration = 3f;

    private static string message = "";
    private static float messageUntil;

    private Rigidbody2D body;
    private NetworkTransform netTransform;
    private Vector2 anchor;
    private Vector2 refPosition;
    private float refElapsed;
    private NetworkBehaviour refParent;
    private bool hasRef;
    private Vector2 spawnPosition;
    private float suspectSince = -1f;
    private float graceUntil;
    private bool correcting;
    private float nextSnap;
    private float nextReport;

    public bool Trusted => suspectSince < 0f && !correcting;

    private bool Validated => IsServerInitialized && Owner.IsValid && !Owner.IsLocalClient;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        message = "";
        messageUntil = 0f;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        spawnPosition = transform.position;
        graceUntil = Time.unscaledTime + spawnGrace;
        anchor = transform.position;
        hasRef = false;
        netTransform = GetComponent<NetworkTransform>();
        if (netTransform != null)
            netTransform.OnDataReceived += OnClientData;
    }

    public override void OnStopServer()
    {
        base.OnStopServer();
        if (netTransform != null)
            netTransform.OnDataReceived -= OnClientData;
    }

    private void Update()
    {
        if (IsOwner)
            OwnerUpdate();
        if (Validated && correcting)
            CorrectionCheck();
    }

    private void OwnerUpdate()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.f9Key.wasPressedThisFrame)
            return;
        float dir = body.linearVelocity.x < -0.01f ? -1f : 1f;
        Vector2 target = body.position + new Vector2(dir * testCheatDistance, 0f);
        body.position = target;
        transform.position = new Vector3(target.x, target.y, transform.position.z);
        Debug.Log("Test cheat: teleported " + testCheatDistance + " units");
    }

    private void CorrectionCheck()
    {
        if (Vector2.Distance(transform.position, anchor) <= tolerance)
        {
            correcting = false;
            hasRef = false;
            graceUntil = Time.unscaledTime + correctionGrace;
        }
        else if (Time.unscaledTime >= nextSnap)
        {
            SendSnap();
        }
    }

    private void OnClientData(NetworkTransform.TransformData prev, NetworkTransform.TransformData next)
    {
        if (!Validated || correcting || next == null)
            return;
        if (Time.unscaledTime < graceUntil || next.Tick == TimeManager.UNSET_TICK)
        {
            SetReference(next);
            return;
        }
        if (!hasRef || prev == null || prev.IsDefault || next.ParentBehaviour != refParent || prev.ParentBehaviour != refParent)
        {
            SetReference(next);
            return;
        }
        float tickDelta = (float)TimeManager.TickDelta;
        float step = next.Tick > prev.Tick ? (next.Tick - prev.Tick) * tickDelta : tickDelta;
        refElapsed += Mathf.Min(step, maxPacketGap);
        float elapsed = refElapsed;
        Vector2 delta = (Vector2)next.Position - refPosition;
        bool ok = Mathf.Abs(delta.x) <= maxHorizontalSpeed * elapsed + tolerance
            && delta.y <= maxRiseSpeed * elapsed + tolerance
            && -delta.y <= maxFallSpeed * elapsed + tolerance;
        if (ok)
        {
            suspectSince = -1f;
            anchor = ToWorld(next);
            if (elapsed >= window)
                SetReference(next);
            return;
        }
        Refuse(delta.magnitude, elapsed);
    }

    private void SetReference(NetworkTransform.TransformData data)
    {
        refPosition = data.Position;
        refElapsed = 0f;
        refParent = data.ParentBehaviour;
        hasRef = data.Tick != TimeManager.UNSET_TICK;
        anchor = ToWorld(data);
    }

    private static Vector2 ToWorld(NetworkTransform.TransformData data)
    {
        if (data.ParentBehaviour != null)
            return data.ParentBehaviour.transform.TransformPoint(data.Position);
        return data.Position;
    }

    private void Refuse(float distance, float seconds)
    {
        suspectSince = -1f;
        correcting = true;
        SendSnap();
        if (Time.unscaledTime < nextReport)
            return;
        nextReport = Time.unscaledTime + reportCooldown;
        System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        string text = "CHEAT REFUSED: " + gameObject.name.ToUpperInvariant() + " TELEPORTED " + distance.ToString("0.0", inv) + " UNITS IN " + seconds.ToString("0.00", inv) + " S";
        Debug.Log("[Server] " + text + ", sent back to " + anchor);
        ShowRefused(text);
    }

    private void SendSnap()
    {
        nextSnap = Time.unscaledTime + snapInterval;
        SnapBack(Owner, anchor);
    }

    [TargetRpc]
    private void SnapBack(NetworkConnection conn, Vector2 position)
    {
        body.linearVelocity = Vector2.zero;
        body.position = position;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    [ObserversRpc]
    private void ShowRefused(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + messageDuration;
    }

    public void OwnerRespawned(Vector2 target)
    {
        if (IsOwner && IsClientInitialized)
            ReportRespawn(target);
    }

    [ServerRpc]
    private void ReportRespawn(Vector2 target)
    {
        if (!IsAllowedRespawn(target))
        {
            Debug.Log("[Server] Respawn to " + target + " refused for player " + OwnerId);
            return;
        }
        suspectSince = -1f;
        correcting = false;
        hasRef = false;
        graceUntil = Time.unscaledTime + respawnGrace;
    }

    private bool IsAllowedRespawn(Vector2 target)
    {
        if (Vector2.Distance(target, spawnPosition) <= respawnRadius)
            return true;
        Charger[] chargers = FindObjectsByType<Charger>(FindObjectsSortMode.None);
        for (int i = 0; i < chargers.Length; i++)
            if (Vector2.Distance(target, chargers[i].transform.position) <= respawnRadius)
                return true;
        return false;
    }

    private void OnGUI()
    {
        if (!IsOwner || Time.unscaledTime >= messageUntil)
            return;
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 28;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = new Color(1f, 0.3f, 0.25f);
        GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 50), message, style);
    }
}
