using FishNet;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Saw : MonoBehaviour
{
    [SerializeField] private float travel = 2.5f;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float pauseTime = 0.4f;
    [SerializeField] private float phaseOffset;
    [SerializeField] private float spinSpeed = 360f;
    [SerializeField] private Transform blade;
    [SerializeField] private LineRenderer track;
    [SerializeField] private float trackPadding = 0.6f;
    [SerializeField] private float killRadius = 0.5f;

    private Rigidbody2D body;
    private Vector2 start;
    private PlayerController[] players;
    private float nextPlayerRefresh;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        start = body.position;
        if (track != null)
        {
            track.useWorldSpace = true;
            track.positionCount = 2;
            track.SetPosition(0, new Vector3(start.x, start.y - trackPadding, 0f));
            track.SetPosition(1, new Vector3(start.x, start.y + travel + trackPadding, 0f));
        }
    }

    private double SharedTime()
    {
        var tm = InstanceFinder.TimeManager;
        if (tm != null && (InstanceFinder.IsServerStarted || InstanceFinder.IsClientStarted))
            return tm.Tick * tm.TickDelta;
        return Time.timeAsDouble;
    }

    private float Offset()
    {
        float move = travel / Mathf.Max(speed, 0.01f);
        float period = 2f * (move + pauseTime);
        float t = (float)((SharedTime() + phaseOffset * period) % period);
        if (t < pauseTime)
            return 0f;
        t -= pauseTime;
        if (t < move)
            return Smooth(t / move) * travel;
        t -= move;
        if (t < pauseTime)
            return travel;
        t -= pauseTime;
        return (1f - Smooth(t / move)) * travel;
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void FixedUpdate()
    {
        if (LevelRestarter.Frozen)
            return;
        Vector2 next = start + Vector2.up * Offset();
        if (CheckPlayers(body.position) || CheckPlayers(next))
            return;
        body.MovePosition(next);
    }

    private bool CheckPlayers(Vector2 center)
    {
        if (Time.time >= nextPlayerRefresh)
        {
            nextPlayerRefresh = Time.time + 0.5f;
            players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        }
        if (players == null)
            return false;
        foreach (PlayerController p in players)
        {
            if (p == null || !p.IsSpawned)
                continue;
            Collider2D col = p.GetComponent<Collider2D>();
            if (col == null)
                continue;
            Vector2 closest = col.bounds.ClosestPoint(center);
            if ((closest - center).sqrMagnitude > killRadius * killRadius)
                continue;
            Fail(p);
            return true;
        }
        return false;
    }

    private static void Fail(PlayerController player)
    {
        if (LevelRestarter.Frozen)
            return;
        if (LevelRestarter.Instance != null)
            LevelRestarter.Instance.RequestRestart();
        else if (player.IsOwner)
            player.Kill();
    }

    private void Update()
    {
        if (blade != null && !LevelRestarter.Frozen)
            blade.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryFail(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryFail(other);
    }

    private static void TryFail(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || !player.enabled)
            return;
        Fail(player);
    }

    private void OnDrawGizmos()
    {
        Vector3 p = Application.isPlaying ? (Vector3)start : transform.position;
        Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.7f);
        Gizmos.DrawLine(p, p + Vector3.up * travel);
        Gizmos.DrawWireSphere(p + Vector3.up * travel, 0.45f);
    }
}
