using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameAudio : MonoBehaviour
{
    private const float HearFull = 9f;
    private const float HearNone = 22f;
    private const float StepDistance = 0.9f;

    private class PlayerState
    {
        public Vector3 lastPos;
        public float stepDistance;
        public float lastVy;
        public bool rising;
        public bool alternate;
    }

    private class LoopState
    {
        public AudioSource source;
        public Vector3 lastPos;
        public float volume;
    }

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly List<AudioSource> pool = new List<AudioSource>();
    private readonly HashSet<PowerSource> subscribed = new HashSet<PowerSource>();
    private readonly Dictionary<PowerTarget, bool> targetStates = new Dictionary<PowerTarget, bool>();
    private readonly Dictionary<PlayerController, PlayerState> players = new Dictionary<PlayerController, PlayerState>();
    private readonly Dictionary<Component, LoopState> loops = new Dictionary<Component, LoopState>();
    private readonly Dictionary<ExitDoorSequence, bool> exits = new Dictionary<ExitDoorSequence, bool>();

    private AudioSource music;
    private AudioListener listener;
    private int poolIndex;
    private float nextScan;
    private float quietUntil;
    private bool wasFrozen;
    private bool musicMuted;

    private const float MusicBase = 0.4f;
    private const string MusicKey = "MusicVolume";
    private const string SfxKey = "SfxVolume";

    public static GameAudio Instance { get; private set; }

    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat(MusicKey, 0.8f); }
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float SfxVolume
    {
        get { return PlayerPrefs.GetFloat(SfxKey, 0.8f); }
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    private float sfxScale = 0.8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Instance != null)
            return;
        GameObject go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        go.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        Instance = this;
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Audio"))
            clips[clip.name] = clip;
        listener = gameObject.AddComponent<AudioListener>();
        for (int i = 0; i < 10; i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            pool.Add(s);
        }
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        music.volume = 0.32f;
        music.playOnAwake = false;
        AudioClip loop;
        if (clips.TryGetValue("music_loop", out loop))
        {
            music.clip = loop;
            music.Play();
        }
        SceneManager.sceneLoaded += OnSceneLoaded;
        quietUntil = Time.unscaledTime + 1f;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
            Instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        quietUntil = Time.unscaledTime + 1f;
        nextScan = 0f;
    }

    public void Play(string clipName, Vector3 position, float volume = 1f, float pitchJitter = 0f)
    {
        AudioClip clip;
        if (!clips.TryGetValue(clipName, out clip))
            return;
        float v = volume * Attenuation(position) * sfxScale;
        if (v <= 0.01f)
            return;
        AudioSource s = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Count;
        s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        s.PlayOneShot(clip, v);
    }

    public void PlayGlobal(string clipName, float volume = 1f)
    {
        AudioClip clip;
        if (!clips.TryGetValue(clipName, out clip))
            return;
        AudioSource s = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Count;
        s.pitch = 1f;
        s.PlayOneShot(clip, volume * sfxScale);
    }

    private float Attenuation(Vector3 position)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return 1f;
        Vector2 d = (Vector2)(position - cam.transform.position);
        return Mathf.Clamp01(1f - (d.magnitude - HearFull) / (HearNone - HearFull));
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.mKey.wasPressedThisFrame)
        {
            musicMuted = !musicMuted;
            music.mute = musicMuted;
        }
        sfxScale = SfxVolume;
        music.volume = MusicBase * MusicVolume;

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.5f;
            Scan();
        }

        bool frozen = LevelRestarter.Frozen;
        if (frozen && !wasFrozen)
            PlayGlobal("fail", 0.9f);
        wasFrozen = frozen;

        UpdateTargets();
        UpdatePlayers();
        UpdateLoops(frozen);
        UpdateExits();
    }

    private void Scan()
    {
        bool otherListener = false;
        foreach (AudioListener l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            if (l != listener && l.enabled)
                otherListener = true;
        listener.enabled = !otherListener;

        foreach (PowerSource source in FindObjectsByType<PowerSource>(FindObjectsSortMode.None))
        {
            if (subscribed.Contains(source))
                continue;
            subscribed.Add(source);
            source.Changed += OnSourceChanged;
        }
        subscribed.RemoveWhere(s => s == null);

        foreach (PowerTarget target in FindObjectsByType<PowerTarget>(FindObjectsSortMode.None))
            if ((target is Door || target is Bridge) && !targetStates.ContainsKey(target))
                targetStates[target] = target.Powered;
        RemoveDead(targetStates);

        foreach (PlayerController p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            if (!players.ContainsKey(p))
                players[p] = new PlayerState { lastPos = p.transform.position };
        RemoveDead(players);

        foreach (Lift lift in FindObjectsByType<Lift>(FindObjectsSortMode.None))
            AddLoop(lift, lift.transform.Find("Platform"), "lift_loop");
        foreach (Saw saw in FindObjectsByType<Saw>(FindObjectsSortMode.None))
            AddLoop(saw, saw.transform, "saw_loop");
        foreach (Crate crate in FindObjectsByType<Crate>(FindObjectsSortMode.None))
            AddLoop(crate, crate.transform, "crate_loop");
        List<Component> deadLoops = new List<Component>();
        foreach (KeyValuePair<Component, LoopState> kv in loops)
            if (kv.Key == null)
                deadLoops.Add(kv.Key);
        foreach (Component c in deadLoops)
            loops.Remove(c);

        foreach (ExitDoorSequence e in FindObjectsByType<ExitDoorSequence>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!exits.ContainsKey(e))
                exits[e] = e.gameObject.activeInHierarchy;
        RemoveDead(exits);
    }

    private static void RemoveDead<TKey, TValue>(Dictionary<TKey, TValue> dict) where TKey : Object
    {
        List<TKey> dead = new List<TKey>();
        foreach (TKey key in dict.Keys)
            if (key == null)
                dead.Add(key);
        foreach (TKey key in dead)
            dict.Remove(key);
    }

    private void AddLoop(Component owner, Transform anchor, string clipName)
    {
        if (owner == null || anchor == null || loops.ContainsKey(owner))
            return;
        AudioClip clip;
        if (!clips.TryGetValue(clipName, out clip))
            return;
        AudioSource s = anchor.gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.volume = 0f;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.Play();
        loops[owner] = new LoopState { source = s, lastPos = anchor.position };
    }

    private void OnSourceChanged(PowerSource source, bool on)
    {
        if (source == null || Time.unscaledTime < quietUntil)
            return;
        if (source is Charger)
            Play(on ? "charger_on" : "charger_off", source.transform.position, 0.8f);
        else
            Play(on ? "button_down" : "button_up", source.transform.position, 0.7f);
    }

    private void UpdateTargets()
    {
        List<PowerTarget> changed = null;
        foreach (KeyValuePair<PowerTarget, bool> kv in targetStates)
        {
            if (kv.Key == null || kv.Key.Powered == kv.Value)
                continue;
            if (changed == null)
                changed = new List<PowerTarget>();
            changed.Add(kv.Key);
        }
        if (changed == null)
            return;
        foreach (PowerTarget t in changed)
        {
            bool on = t.Powered;
            targetStates[t] = on;
            if (Time.unscaledTime < quietUntil)
                continue;
            if (t is Door)
                Play(on ? "door_open" : "door_close", t.transform.position, 0.8f);
            else
                Play(on ? "bridge_extend" : "bridge_retract", t.transform.position, 0.7f);
        }
    }

    private void UpdatePlayers()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        foreach (KeyValuePair<PlayerController, PlayerState> kv in players)
        {
            PlayerController p = kv.Key;
            PlayerState st = kv.Value;
            if (p == null)
                continue;
            Vector3 pos = p.transform.position;
            Vector3 delta = pos - st.lastPos;
            st.lastPos = pos;
            if (delta.magnitude > 2f)
            {
                st.stepDistance = 0f;
                st.lastVy = 0f;
                continue;
            }
            float vx = delta.x / dt;
            float vy = delta.y / dt;
            bool grounded = Mathf.Abs(vy) < 0.6f;

            if (grounded && Mathf.Abs(vx) > 1.5f)
            {
                st.stepDistance += Mathf.Abs(delta.x);
                if (st.stepDistance >= StepDistance)
                {
                    st.stepDistance = 0f;
                    st.alternate = !st.alternate;
                    Play(st.alternate ? "step_a" : "step_b", pos, 0.45f, 0.06f);
                }
            }

            if (!st.rising && vy > 6f)
                Play("jump", pos, 0.5f, 0.04f);
            st.rising = vy > 3f;

            if (st.lastVy < -6f && vy > -1f)
                Play("land", pos, 0.55f, 0.05f);
            st.lastVy = vy;
        }
    }

    private void UpdateLoops(bool frozen)
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        foreach (KeyValuePair<Component, LoopState> kv in loops)
        {
            LoopState st = kv.Value;
            if (kv.Key == null || st.source == null)
                continue;
            Vector3 pos = st.source.transform.position;
            Vector3 delta = pos - st.lastPos;
            st.lastPos = pos;
            float target = 0f;
            if (!frozen)
            {
                if (kv.Key is Saw)
                    target = 0.28f;
                else if (kv.Key is Lift)
                    target = Mathf.Abs(delta.y) / dt > 0.2f ? 0.45f : 0f;
                else if (kv.Key is Crate)
                    target = Mathf.Abs(delta.x) / dt > 0.6f && Mathf.Abs(delta.y) / dt < 0.4f ? 0.4f : 0f;
            }
            target *= Attenuation(pos) * sfxScale;
            st.volume = Mathf.MoveTowards(st.volume, target, dt * 3f);
            st.source.volume = st.volume;
        }
    }

    private void UpdateExits()
    {
        List<ExitDoorSequence> opened = null;
        foreach (KeyValuePair<ExitDoorSequence, bool> kv in exits)
        {
            if (kv.Key == null)
                continue;
            bool active = kv.Key.gameObject.activeInHierarchy;
            if (active == kv.Value)
                continue;
            if (opened == null)
                opened = new List<ExitDoorSequence>();
            opened.Add(kv.Key);
        }
        if (opened == null)
            return;
        foreach (ExitDoorSequence e in opened)
        {
            bool active = e.gameObject.activeInHierarchy;
            exits[e] = active;
            if (!active)
                continue;
            Play("door_open", e.transform.position, 0.9f);
            PlayGlobal("level_complete", 0.8f);
        }
    }
}
