using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string ArtDir = "Assets/Art/Menu/";
    private const string SourceLevel = "Assets/Scenes/Level 1.unity";

    private static readonly Color Cyan = new Color(0.22f, 0.84f, 0.91f);
    private static readonly Color Orange = new Color(0.96f, 0.64f, 0.23f);
    private static readonly Color TextColor = new Color(0.79f, 0.83f, 0.9f);
    private static readonly Color Dim = new Color(0.45f, 0.52f, 0.62f);
    private static readonly Color PanelTint = new Color(0.45f, 0.55f, 0.7f, 0.97f);

    private static readonly string[] LevelScenes = { "Level 1", "Level 2", "Level 3", "Level 4", "Level 5", "Level 6" };
    private static readonly string[] LevelTitles = { "CONTROL ROOM", "SPIKE VALLEY", "TWIN WEIGHT", "U-TURN TOWER", "TIMING LINE", "TWIN WINGS" };

    private static Texture2D font;
    private static Sprite buttonSprite;
    private static Sprite panelSprite;
    private static Sprite solidSprite;

    [MenuItem("Tools/DUO-BOT/Configure Menu Art")]
    public static void ConfigureArt()
    {
        foreach (string file in Directory.GetFiles(ArtDir, "*.png"))
        {
            string path = file.Replace('\\', '/');
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
                continue;
            string name = Path.GetFileNameWithoutExtension(path);
            bool smooth = name == "MenuBg" || name == "LightCone" || name == "Glow" || name.StartsWith("Thumb_");
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = 100;
            ti.maxTextureSize = 2048;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.spriteBorder = name == "ButtonFrame" || name == "PanelFrame" ? new Vector4(4, 4, 4, 4) : Vector4.zero;
            ti.SaveAndReimport();
        }
    }

    [MenuItem("Tools/DUO-BOT/Render Level Thumbnails")]
    public static void RenderThumbnails()
    {
        for (int i = 0; i < LevelScenes.Length; i++)
        {
            string scenePath = "Assets/Scenes/" + LevelScenes[i] + ".unity";
            if (!File.Exists(scenePath))
                continue;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            LevelBounds bounds = Object.FindFirstObjectByType<LevelBounds>();
            Vector2 min = new Vector2(-1f, -1f);
            Vector2 max = new Vector2(46f, 9f);
            if (bounds != null)
            {
                SerializedObject so = new SerializedObject(bounds);
                min = so.FindProperty("min").vector2Value;
                max = so.FindProperty("max").vector2Value;
            }
            Vector2 size = max - min;
            int width = 960;
            int height = Mathf.Max(64, Mathf.RoundToInt(width * size.y / size.x));
            GameObject camGo = new GameObject("ThumbCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size.y * 0.5f;
            cam.aspect = size.x / size.y;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            camGo.transform.position = new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, -20f);
            RenderTexture rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(ArtDir + "Thumb_Level" + (i + 1) + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
        }
        AssetDatabase.Refresh();
        ConfigureArt();
    }

    [MenuItem("Tools/DUO-BOT/Build Main Menu")]
    public static void Build()
    {
        ConfigureArt();
        font = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "PixelFont.png");
        buttonSprite = Load("ButtonFrame");
        panelSprite = Load("PanelFrame");
        solidSprite = Load("SolidBox");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        System.Type urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
        if (urp != null)
            camGo.AddComponent(urp);

        GameObject nm = CopyNetworkManager(scene);
        BuildMenuCanvas(nm);
        BuildInGameCanvas(nm);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == ScenePath);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static Sprite Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + name + ".png");
    }

    private static GameObject CopyNetworkManager(Scene menu)
    {
        Scene level = EditorSceneManager.OpenScene(SourceLevel, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(menu);
        GameObject source = null;
        foreach (GameObject root in level.GetRootGameObjects())
            if (root.GetComponent<FishNet.Managing.NetworkManager>() != null)
                source = root;
        GameObject copy = Object.Instantiate(source);
        copy.name = "NetworkManager";
        SceneManager.MoveGameObjectToScene(copy, menu);
        EditorSceneManager.CloseScene(level, true);

        FishNet.Managing.Timing.TimeManager tm = copy.GetComponent<FishNet.Managing.Timing.TimeManager>();
        if (tm == null)
            tm = copy.AddComponent<FishNet.Managing.Timing.TimeManager>();
        SerializedObject tso = new SerializedObject(tm);
        SerializedProperty rate = tso.FindProperty("_tickRate");
        if (rate != null)
        {
            rate.intValue = 60;
            tso.ApplyModifiedPropertiesWithoutUndo();
        }

        foreach (MonoBehaviour mb in copy.GetComponents<MonoBehaviour>())
        {
            if (mb == null)
                continue;
            string type = mb.GetType().Name;
            if (type == "RelayHud" || type == "NetworkHud")
                Object.DestroyImmediate(mb);
        }
        FishNet.Component.Spawning.PlayerSpawner spawner = copy.GetComponent<FishNet.Component.Spawning.PlayerSpawner>();
        if (spawner != null)
            Object.DestroyImmediate(spawner);
        if (copy.GetComponent<InGameMenu>() == null)
            copy.AddComponent<InGameMenu>();

        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.transform.SetParent(copy.transform, false);
        return copy;
    }

    private static Canvas NewCanvas(string name, Transform parent, int order)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (parent != null)
            go.transform.SetParent(parent, false);
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        canvas.pixelPerfect = false;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static RectTransform Node(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rt = Node(name, parent, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Image Img(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color, bool sliced)
    {
        RectTransform rt = Node(name, parent, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sliced)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.25f;
        }
        return img;
    }

    private static PixelText Txt(string name, Transform parent, string text, Vector2 pos, float width, int px, Color color, PixelText.Align align)
    {
        int lines = text.Split('\n').Length;
        RectTransform rt = Node(name, parent, pos, new Vector2(width, Mathf.Max(1, lines) * 10f * px));
        PixelText t = rt.gameObject.AddComponent<PixelText>();
        t.Configure(font, text, color, px, align, true);
        return t;
    }

    private static MenuButton Btn(string name, Transform parent, string label, Vector2 pos, Vector2 size, int px)
    {
        Image frame = Img(name, parent, buttonSprite, pos, size, new Color(0.42f, 0.5f, 0.62f), true);
        frame.raycastTarget = true;
        MenuButton button = frame.gameObject.AddComponent<MenuButton>();
        PixelText text = Txt("Label", frame.transform, label, Vector2.zero, size.x - 40f, px, TextColor, PixelText.Align.Center);
        PixelText arrow = Txt("Arrow", frame.transform, ">", new Vector2(-size.x * 0.5f + 30f, 0f), 40f, px, Cyan, PixelText.Align.Center);
        arrow.gameObject.SetActive(false);
        button.Configure(text, arrow);
        return button;
    }

    private static PixelInputBox Input(string name, Transform parent, Vector2 pos, Vector2 size, string placeholder, string allowed, int length)
    {
        Image frame = Img(name, parent, buttonSprite, pos, size, new Color(0.42f, 0.5f, 0.62f), true);
        frame.raycastTarget = true;
        PixelInputBox box = frame.gameObject.AddComponent<PixelInputBox>();
        PixelText text = Txt("Value", frame.transform, placeholder, Vector2.zero, size.x - 40f, 5, Color.white, PixelText.Align.Center);
        box.Configure(text, placeholder, allowed, length);
        return box;
    }

    private static Image OnBg(Image img, float x, float y)
    {
        RectTransform rt = img.rectTransform;
        Vector2 anchor = new Vector2(x / 1920f, 1f - y / 1080f);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.anchoredPosition = Vector2.zero;
        return img;
    }

    private static Vector2 Px(float x, float y)
    {
        return new Vector2(x - 960f, 540f - y);
    }

    private static void Set(SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p != null)
            p.objectReferenceValue = value;
        else
            Debug.LogWarning("Missing field " + field);
    }

    private static void BuildMenuCanvas(GameObject nm)
    {
        Canvas canvas = NewCanvas("MenuCanvas", null, 0);
        Transform c = canvas.transform;

        RectTransform bgRoot = Stretch("Background", c);
        Image bg = Img("BgImage", bgRoot, Load("MenuBg"), Vector2.zero, new Vector2(2000f, 1125f), Color.white, false);
        AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;
        Transform ambient = bg.transform;
        Image glow = OnBg(Img("MonitorGlow", ambient, Load("Glow"), Vector2.zero, new Vector2(380f, 260f), new Color(0.22f, 0.84f, 0.91f, 0.15f), false), 970f, 515f);
        glow.gameObject.AddComponent<UiBlink>().Configure(glow, UiBlink.Mode.Sine, 0.05f, 0.16f, 1.3f, 0f);
        Color[] lightColors = { Cyan, Orange, new Color(0.9f, 0.3f, 0.3f), new Color(0.3f, 0.9f, 0.5f), Cyan };
        for (int i = 0; i < 5; i++)
        {
            Image l = OnBg(Img("StatusLight" + i, ambient, solidSprite, Vector2.zero, new Vector2(14f, 14f), lightColors[i], false), 818f + i * 78f, 349f);
            l.gameObject.AddComponent<UiBlink>().Configure(l, UiBlink.Mode.Step, 0.15f, 1f, 0.6f + i * 0.27f, i * 0.37f);
        }
        Image gear = OnBg(Img("Gear", ambient, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Tiles/Saw.png"), Vector2.zero, new Vector2(240f, 240f), new Color(0.2f, 0.26f, 0.36f), false), 1720f, 770f);
        gear.gameObject.AddComponent<UiSpin>().Configure(18f);
        Image saw = OnBg(Img("Saw", ambient, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Tiles/Saw.png"), Vector2.zero, new Vector2(130f, 130f), Color.white, false), 1590f, 872f);
        saw.gameObject.AddComponent<UiSpin>().Configure(-200f);

        RectTransform dust = Stretch("Dust", ambient);
        Random.InitState(7);
        for (int i = 0; i < 42; i++)
        {
            float s = Random.Range(5f, 11f);
            Img("Mote" + i, dust, Load("Dust"), new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f)), new Vector2(s, s), new Color(0.85f, 0.92f, 1f, Random.Range(0.12f, 0.35f)), false);
        }
        dust.gameObject.AddComponent<UiScroller>().Configure(new Vector2(6f, 22f), 14f, 0.8f, true);

        Sprite bolt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Bolt.png");
        Sprite nut = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Nut.png");
        Image boltImg = Img("Bolt", ambient, bolt, Vector2.zero, new Vector2(112f, 128f), Color.white, false);
        boltImg.rectTransform.pivot = new Vector2(0.5f, 0f);
        OnBg(boltImg, 330f, 838f);
        Image nutImg = Img("Nut", ambient, nut, Vector2.zero, new Vector2(112f, 128f), Color.white, false);
        nutImg.rectTransform.pivot = new Vector2(0.5f, 0f);
        OnBg(nutImg, 480f, 838f);

        Image title = Img("Title", c, Load("Title"), new Vector2(-525f, 385f), new Vector2(630f, 154f), Color.white, false);
        title.gameObject.AddComponent<UiBob>().Configure(new Vector2(0f, 4f), 1.1f, 0f, 0f);
        Txt("Subtitle", c, "CO-OP FACTORY ESCAPE", new Vector2(-525f, 282f), 630f, 4, Cyan, PixelText.Align.Left);
        Txt("Tagline", c, "2 PLAYERS  ONLINE", new Vector2(-525f, 242f), 630f, 3, Dim, PixelText.Align.Left);

        Vector2 panelPos = new Vector2(500f, 10f);
        Vector2 panelSize = new Vector2(580f, 620f);

        Image mainPanel = Img("MainPanel", c, panelSprite, panelPos, panelSize, PanelTint, true);
        Txt("Header", mainPanel.transform, "MAIN MENU", new Vector2(0f, 235f), 520f, 5, Cyan, PixelText.Align.Center);
        MenuButton playOnline = Btn("PlayOnline", mainPanel.transform, "PLAY ONLINE", new Vector2(0f, 110f), new Vector2(460f, 92f), 4);
        MenuButton local = Btn("LocalNetwork", mainPanel.transform, "LOCAL NETWORK", new Vector2(0f, -5f), new Vector2(460f, 92f), 4);
        MenuButton quit = Btn("Quit", mainPanel.transform, "QUIT", new Vector2(0f, -120f), new Vector2(460f, 92f), 4);
        Txt("Hint", mainPanel.transform, "HOST PICKS THE LEVEL", new Vector2(0f, -240f), 520f, 2, Dim, PixelText.Align.Center);

        Image onlinePanel = Img("OnlinePanel", c, panelSprite, panelPos, panelSize, PanelTint, true);
        Txt("Header", onlinePanel.transform, "PLAY ONLINE", new Vector2(0f, 235f), 520f, 5, Cyan, PixelText.Align.Center);
        MenuButton hostOnline = Btn("HostGame", onlinePanel.transform, "HOST GAME", new Vector2(0f, 140f), new Vector2(460f, 88f), 4);
        Txt("JoinLabel", onlinePanel.transform, "JOIN WITH CODE", new Vector2(0f, 55f), 460f, 3, Dim, PixelText.Align.Center);
        PixelInputBox codeInput = Input("CodeInput", onlinePanel.transform, new Vector2(0f, -5f), new Vector2(460f, 84f), "TYPE CODE", "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789", 8);
        MenuButton joinOnline = Btn("Join", onlinePanel.transform, "JOIN", new Vector2(0f, -105f), new Vector2(460f, 84f), 4);
        MenuButton onlineBack = Btn("Back", onlinePanel.transform, "BACK", new Vector2(0f, -215f), new Vector2(300f, 70f), 3);

        Image localPanel = Img("LocalPanel", c, panelSprite, panelPos, panelSize, PanelTint, true);
        Txt("Header", localPanel.transform, "LOCAL NETWORK", new Vector2(0f, 235f), 520f, 5, Cyan, PixelText.Align.Center);
        MenuButton hostLocal = Btn("HostLocal", localPanel.transform, "HOST LOCAL", new Vector2(0f, 140f), new Vector2(460f, 88f), 4);
        Txt("JoinLabel", localPanel.transform, "JOIN BY IP AND PORT", new Vector2(0f, 55f), 460f, 3, Dim, PixelText.Align.Center);
        PixelInputBox addressInput = Input("AddressInput", localPanel.transform, new Vector2(0f, -5f), new Vector2(460f, 84f), "127.0.0.1:7770", "0123456789.:", 21);
        MenuButton joinLocal = Btn("Join", localPanel.transform, "JOIN", new Vector2(0f, -105f), new Vector2(460f, 84f), 4);
        MenuButton localBack = Btn("Back", localPanel.transform, "BACK", new Vector2(0f, -215f), new Vector2(300f, 70f), 3);

        PixelText status = Txt("Status", c, "", new Vector2(500f, -345f), 760f, 3, Orange, PixelText.Align.Center);

        Image lobby = Img("LobbyPanel", c, panelSprite, new Vector2(380f, -10f), new Vector2(1080f, 900f), PanelTint, true);
        Transform lt = lobby.transform;
        float lx = -350f;
        Txt("Header", lt, "LOBBY", new Vector2(lx, 390f), 320f, 6, Cyan, PixelText.Align.Center);
        PixelText role = Txt("Role", lt, "YOU ARE THE HOST", new Vector2(lx, 335f), 340f, 2, Dim, PixelText.Align.Center);
        PixelText codeLabel = Txt("CodeLabel", lt, "JOIN CODE", new Vector2(lx, 280f), 340f, 3, Dim, PixelText.Align.Center);
        PixelText codeText = Txt("Code", lt, "------", new Vector2(lx, 225f), 340f, 6, Orange, PixelText.Align.Center);
        MenuButton copy = Btn("Copy", lt, "COPY", new Vector2(lx, 160f), new Vector2(180f, 60f), 3);
        Txt("PlayersLabel", lt, "PLAYERS", new Vector2(lx, 95f), 340f, 3, Dim, PixelText.Align.Center);
        Image boltIcon = Img("BoltIcon", lt, bolt, new Vector2(lx - 140f, 42f), new Vector2(42f, 48f), Color.white, false);
        PixelText boltStatus = Txt("BoltStatus", lt, "BOLT  @ READY", new Vector2(lx + 30f, 42f), 280f, 3, TextColor, PixelText.Align.Left);
        Image nutIcon = Img("NutIcon", lt, nut, new Vector2(lx - 140f, -20f), new Vector2(42f, 48f), Color.white, false);
        PixelText nutStatus = Txt("NutStatus", lt, "NUT   WAITING", new Vector2(lx + 30f, -20f), 280f, 3, TextColor, PixelText.Align.Left);
        boltIcon.preserveAspect = true;
        nutIcon.preserveAspect = true;
        PixelText selection = Txt("Selection", lt, "SELECTED\nLEVEL 1", new Vector2(lx, -120f), 340f, 4, Cyan, PixelText.Align.Center);
        PixelText waiting = Txt("Waiting", lt, "WAITING FOR HOST", new Vector2(lx, -215f), 340f, 3, Orange, PixelText.Align.Center);
        MenuButton start = Btn("Start", lt, "START", new Vector2(lx, -300f), new Vector2(320f, 96f), 5);
        MenuButton leave = Btn("Leave", lt, "LEAVE", new Vector2(lx, -395f), new Vector2(320f, 64f), 3);

        float rx = 185f;
        Txt("LevelHeader", lt, "SELECT LEVEL", new Vector2(rx, 390f), 640f, 4, Cyan, PixelText.Align.Center);
        MenuButton[] cards = new MenuButton[LevelScenes.Length];
        PixelText[] tags = new PixelText[LevelScenes.Length];
        for (int i = 0; i < LevelScenes.Length; i++)
        {
            Vector2 pos = new Vector2(rx, 305f - i * 124f);
            Image frame = Img("Level" + (i + 1), lt, buttonSprite, pos, new Vector2(660f, 112f), new Color(0.42f, 0.5f, 0.62f), true);
            frame.raycastTarget = true;
            MenuButton card = frame.gameObject.AddComponent<MenuButton>();
            Sprite thumb = Load("Thumb_Level" + (i + 1));
            Image thumbImg = Img("Thumb", frame.transform, thumb != null ? thumb : solidSprite, new Vector2(-135f, 0f), new Vector2(350f, 76f), thumb != null ? Color.white : new Color(0.08f, 0.1f, 0.15f), false);
            thumbImg.preserveAspect = false;
            Txt("Number", frame.transform, "LEVEL " + (i + 1), new Vector2(190f, 22f), 250f, 3, Dim, PixelText.Align.Left);
            PixelText titleText = Txt("Title", frame.transform, LevelTitles[i], new Vector2(190f, -18f), 250f, 3, TextColor, PixelText.Align.Left);
            tags[i] = Txt("Tag", frame.transform, "", new Vector2(-135f, 0f), 350f, 5, Orange, PixelText.Align.Center);
            card.Configure(titleText, null);
            cards[i] = card;
        }

        MainMenuController controller = canvas.gameObject.AddComponent<MainMenuController>();
        SerializedObject so = new SerializedObject(controller);
        Set(so, "mainPanel", mainPanel.gameObject);
        Set(so, "onlinePanel", onlinePanel.gameObject);
        Set(so, "localPanel", localPanel.gameObject);
        Set(so, "lobbyPanel", lobby.gameObject);
        Set(so, "playOnlineButton", playOnline);
        Set(so, "localButton", local);
        Set(so, "quitButton", quit);
        Set(so, "hostOnlineButton", hostOnline);
        Set(so, "joinOnlineButton", joinOnline);
        Set(so, "onlineBackButton", onlineBack);
        Set(so, "codeInput", codeInput);
        Set(so, "hostLocalButton", hostLocal);
        Set(so, "joinLocalButton", joinLocal);
        Set(so, "localBackButton", localBack);
        Set(so, "addressInput", addressInput);
        Set(so, "statusText", status);
        Set(so, "roleText", role);
        Set(so, "codeLabel", codeLabel);
        Set(so, "codeText", codeText);
        Set(so, "copyButton", copy);
        Set(so, "boltStatus", boltStatus);
        Set(so, "nutStatus", nutStatus);
        Set(so, "selectionText", selection);
        Set(so, "waitingText", waiting);
        Set(so, "startButton", start);
        Set(so, "leaveButton", leave);
        SerializedProperty cardProp = so.FindProperty("levelCards");
        SerializedProperty tagProp = so.FindProperty("levelTags");
        SerializedProperty levelProp = so.FindProperty("levels");
        cardProp.arraySize = cards.Length;
        tagProp.arraySize = tags.Length;
        levelProp.arraySize = cards.Length;
        for (int i = 0; i < cards.Length; i++)
        {
            cardProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            tagProp.GetArrayElementAtIndex(i).objectReferenceValue = tags[i];
            levelProp.GetArrayElementAtIndex(i).FindPropertyRelative("sceneName").stringValue = LevelScenes[i];
            levelProp.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue = LevelTitles[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        onlinePanel.gameObject.SetActive(false);
        localPanel.gameObject.SetActive(false);
        lobby.gameObject.SetActive(false);
    }

    private static void BuildInGameCanvas(GameObject nm)
    {
        Canvas canvas = NewCanvas("InGameCanvas", nm.transform, 100);
        Transform c = canvas.transform;
        PixelText hint = Txt("Hint", c, "ESC  MENU", Vector2.zero, 260f, 3, Dim, PixelText.Align.Right);
        RectTransform hrt = (RectTransform)hint.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(1f, 1f);
        hrt.pivot = new Vector2(1f, 1f);
        hrt.anchoredPosition = new Vector2(-30f, -24f);

        Image overlay = Img("Overlay", c, solidSprite, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f), false);
        overlay.rectTransform.anchorMin = Vector2.zero;
        overlay.rectTransform.anchorMax = Vector2.one;
        overlay.rectTransform.offsetMin = Vector2.zero;
        overlay.rectTransform.offsetMax = Vector2.zero;
        overlay.raycastTarget = true;
        Image panel = Img("Panel", overlay.transform, panelSprite, Vector2.zero, new Vector2(700f, 820f), PanelTint, true);
        Txt("Header", panel.transform, "MENU", Vector2.zero, 560f, 6, Cyan, PixelText.Align.Center);
        PixelText code = Txt("Code", panel.transform, "", Vector2.zero, 600f, 4, Orange, PixelText.Align.Center);
        MenuButton resume = Btn("Resume", panel.transform, "RESUME", Vector2.zero, new Vector2(480f, 88f), 4);
        MenuButton lobby = Btn("Lobby", panel.transform, "BACK TO LOBBY", Vector2.zero, new Vector2(480f, 88f), 4);
        PixelText info = Txt("Info", panel.transform, "", Vector2.zero, 600f, 2, Dim, PixelText.Align.Center);
        overlay.gameObject.SetActive(false);

        InGameMenu menu = nm.GetComponent<InGameMenu>();
        SerializedObject so = new SerializedObject(menu);
        Set(so, "root", canvas.gameObject);
        Set(so, "overlay", overlay.gameObject);
        Set(so, "hintText", hint);
        Set(so, "codeText", code);
        Set(so, "infoText", info);
        Set(so, "resumeButton", resume);
        Set(so, "lobbyButton", lobby);
        so.ApplyModifiedPropertiesWithoutUndo();
        AddSettingsAndLayout(panel.rectTransform, menu);
        canvas.gameObject.SetActive(false);
    }

    [MenuItem("Tools/DUO-BOT/Upgrade In-Game Menu")]
    public static void UpgradeInGameMenu()
    {
        font = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "PixelFont.png");
        buttonSprite = Load("ButtonFrame");
        panelSprite = Load("PanelFrame");
        solidSprite = Load("SolidBox");
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        InGameMenu menu = Object.FindFirstObjectByType<InGameMenu>(FindObjectsInactive.Include);
        if (menu == null)
        {
            Debug.LogWarning("InGameMenu not found in " + ScenePath);
            return;
        }
        SerializedObject so = new SerializedObject(menu);
        GameObject overlay = so.FindProperty("overlay").objectReferenceValue as GameObject;
        Transform panel = overlay != null ? overlay.transform.Find("Panel") : null;
        if (panel == null)
        {
            Debug.LogWarning("In-game menu panel not found");
            return;
        }
        AddSettingsAndLayout((RectTransform)panel, menu);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AddSettingsAndLayout(RectTransform panel, InGameMenu menu)
    {
        panel.sizeDelta = new Vector2(700f, 820f);
        Place(panel, "Header", 330f);
        Place(panel, "Code", 262f);
        Place(panel, "Resume", 170f);
        Place(panel, "Lobby", 70f);
        Place(panel, "Info", -330f);

        SerializedObject so = new SerializedObject(menu);
        if (panel.Find("MainMenu") == null)
        {
            MenuButton mainMenu = Btn("MainMenu", panel, "MAIN MENU", new Vector2(0f, -30f), new Vector2(480f, 88f), 4);
            Set(so, "mainMenuButton", mainMenu);
        }
        if (panel.Find("MusicRow") == null)
            AddVolumeRow(panel, so, "MusicRow", "MUSIC", -140f, "musicDownButton", "musicUpButton", "musicValueText");
        if (panel.Find("SfxRow") == null)
            AddVolumeRow(panel, so, "SfxRow", "SOUND", -235f, "sfxDownButton", "sfxUpButton", "sfxValueText");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Place(Transform panel, string child, float y)
    {
        Transform t = panel.Find(child);
        if (t != null)
            ((RectTransform)t).anchoredPosition = new Vector2(0f, y);
    }

    private static void AddVolumeRow(Transform panel, SerializedObject so, string rowName, string label, float y, string downField, string upField, string valueField)
    {
        RectTransform row = Node(rowName, panel, new Vector2(0f, y), new Vector2(600f, 80f));
        Txt("Label", row, label, new Vector2(-185f, 0f), 220f, 4, TextColor, PixelText.Align.Left);
        MenuButton down = Btn("Down", row, "-", new Vector2(40f, 0f), new Vector2(80f, 72f), 4);
        PixelText value = Txt("Value", row, "80%", new Vector2(155f, 0f), 130f, 4, Orange, PixelText.Align.Center);
        MenuButton up = Btn("Up", row, "+", new Vector2(270f, 0f), new Vector2(80f, 72f), 4);
        down.transform.Find("Arrow").gameObject.SetActive(false);
        up.transform.Find("Arrow").gameObject.SetActive(false);
        down.Configure(down.Label, null);
        up.Configure(up.Label, null);
        Set(so, downField, down);
        Set(so, upField, up);
        Set(so, valueField, value);
    }
}
