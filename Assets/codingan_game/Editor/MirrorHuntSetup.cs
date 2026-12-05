using System.Linq;
using UnityEditor;
using UnityEngine;

// Menu: Tools > Setup Mirror Hunt (3.2)
// Masang gameplay "mencari cermin" di kamar versi awal (object "Room" / ExpandedRoom.png):
//   - 3 tirai (jendela ke-3, 4, 5 dari kiri) yang bisa ditutup
//   - lampu lilin di dinding (lore)
//   - cermin + kilau di meja kecil antara dua kursi
//   - MirrorHuntGame (shard, kesadaran, menang/kalah)
// Aman dijalanin ulang. Bisa di-Undo.
public static class MirrorHuntSetup
{
    const string Art = "Assets/background/2D RPG assets/MirrorHunt/";
    const string CrystalPath = "Assets/background/2D RPG assets/crystals.png";
    const string HeartbeatPath = "Assets/Audio/RPG/heartbeat.wav";

    // kamar versi awal: pixel art 140x124 di-scale 5x, PPU 62
    const float PX = 5f / 62f;
    static Vector2 W(float nx, float ny) => new Vector2((nx - 70f) * PX, (62f - ny) * PX);

    static readonly int[] CurtainWindows = { 61, 87, 113 };   // x kiri jendela (pixel)

    [MenuItem("Tools/Setup Mirror Hunt (3.2)")]
    public static void Setup()
    {
        if (GameObject.Find("Room") == null)
        {
            EditorUtility.DisplayDialog("Setup Mirror Hunt",
                "Object \"Room\" nggak ketemu. Setup ini dibuat buat kamar versi awal (Tools > Setup RPG Bedroom versi lama / ExpandedRoom.png).", "OK");
            return;
        }

        // pastiin textbox, PlayerInteract, dll udah kepasang
        InteractionSetup.Setup();

        // ---------- import aset ----------
        ImportSprite(Art + "Curtain_Closed.png", new Vector2(0.5f, 0f));
        ImportSprite(Art + "Sconce_0.png", new Vector2(0.5f, 0f));
        ImportSprite(Art + "Sconce_1.png", new Vector2(0.5f, 0f));
        ImportSprite(Art + "Mirror.png", new Vector2(0.5f, 0f));
        ImportSprite(Art + "Glimmer.png", new Vector2(0.5f, 0.5f));
        var cti = AssetImporter.GetAtPath(CrystalPath) as TextureImporter;
        if (cti != null && cti.filterMode != FilterMode.Point) { cti.filterMode = FilterMode.Point; cti.SaveAndReimport(); }
        var shard = AssetDatabase.LoadAllAssetsAtPath(CrystalPath).OfType<Sprite>().FirstOrDefault();
        if (shard == null) Debug.LogWarning("Sprite kristal nggak ketemu di " + CrystalPath);

        // ---------- bersihin versi lama ----------
        var old = GameObject.Find("MirrorHunt");
        if (old != null) Undo.DestroyObjectImmediate(old);

        // jendela lama (satu trigger panjang) diganti 3 tirai
        var jendela = GameObject.Find("Interact_Jendela");
        if (jendela != null) { Undo.RecordObject(jendela, "Setup Mirror Hunt"); jendela.SetActive(false); }

        // intro sekarang diurus MirrorHuntGame
        foreach (var intro in Object.FindObjectsByType<RPGSceneIntro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(intro.gameObject, "Setup Mirror Hunt");
            intro.gameObject.SetActive(false);
        }

        var root = new GameObject("MirrorHunt");
        Undo.RegisterCreatedObjectUndo(root, "Setup Mirror Hunt");
        var game = root.AddComponent<MirrorHuntGame>();

        // ---------- tirai ----------
        var curtainSprite = Load(Art + "Curtain_Closed.png");
        var curtains = new MirrorHuntGame.Curtain[CurtainWindows.Length];
        for (int i = 0; i < CurtainWindows.Length; i++)
        {
            int x0 = CurtainWindows[i];
            var go = Child(root, "Tirai_" + (i + 1));
            go.transform.position = W(x0 + 9f, 52f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = curtainSprite;
            sr.sortingOrder = -9;
            sr.enabled = false;

            var trig = Box(go, "Interact", x0, 52, x0 + 18, 58);
            var it = trig.AddComponent<Interactable>();
            it.lines = new string[0];

            var spawn = Child(go, "ShardSpawn");
            spawn.transform.position = W(x0 + 9f, 28f);

            curtains[i] = new MirrorHuntGame.Curtain { trigger = it, closedSprite = sr, spawnPoint = spawn.transform };
        }

        // ---------- lampu lilin di dinding (di pilar antara tirai 1 & 2) ----------
        var sconce = Child(root, "LampuDinding");
        sconce.transform.position = W(83f, 35f);
        var ssr = sconce.AddComponent<SpriteRenderer>();
        ssr.sprite = Load(Art + "Sconce_0.png");
        ssr.sortingOrder = 41; // sumber cahaya: nggak ikut gelap
        var fb = sconce.AddComponent<SpriteFlipbook>();
        fb.frames = new[] { Load(Art + "Sconce_0.png"), Load(Art + "Sconce_1.png") };
        fb.fps = 5f;
        var sTrig = Box(sconce, "Interact", 79, 52, 87, 58);
        var sIt = sTrig.AddComponent<Interactable>();
        sIt.lines = new[] { "Candles. No switch, no outlet... Where am I?" };

        // ---------- cermin & kilau di meja ----------
        var mirror = Child(root, "Cermin");
        mirror.transform.position = W(40.5f, 54f);
        var msr = mirror.AddComponent<SpriteRenderer>();
        msr.sprite = Load(Art + "Mirror.png");
        msr.sortingOrder = -8;
        msr.color = new Color(1, 1, 1, 0);

        var glim = Child(root, "Kilau");
        glim.transform.position = W(40.5f, 50.5f);
        var gsr = glim.AddComponent<SpriteRenderer>();
        gsr.sprite = Load(Art + "Glimmer.png");
        gsr.sortingOrder = 41;
        gsr.color = new Color(1, 1, 1, 0);

        // ---------- kasur & meja ----------
        var kasur = FindInteractable("Interact_Kasur");
        if (kasur != null)
        {
            Undo.RecordObject(kasur, "Setup Mirror Hunt");
            kasur.speaker = "";
            kasur.lines = new[] { "I fell asleep in a shop. Not here. I remember that much." };
            EditorUtility.SetDirty(kasur);
        }
        var meja = FindInteractable("Interact_Meja");
        if (meja != null)
        {
            Undo.RecordObject(meja, "Setup Mirror Hunt");
            meja.lines = new string[0]; // diurus MirrorHuntGame
            EditorUtility.SetDirty(meja);
        }
        else Debug.LogWarning("Interact_Meja nggak ketemu, cermin nggak bisa diambil.");

        // ---------- manager ----------
        var mover = Object.FindFirstObjectByType<PLayer_movement>();
        game.player = mover != null ? mover.transform : null;
        game.curtains = curtains;
        game.desk = meja;
        game.mirrorSprite = msr;
        game.glimmerSprite = gsr;
        game.shardSprite = shard;
        game.heartbeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HeartbeatPath);
        Vector2 a = W(3, 117), b = W(137, 52);
        game.floorArea = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        EditorUtility.SetDirty(game);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Mirror Hunt (3.2) siap. Jangan lupa Ctrl+S.");
    }

    // ---------------- helper ----------------

    static void ImportSprite(string path, Vector2 pivot)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning("Nggak ketemu: " + path); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 12.4f;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom;
        s.spritePivot = pivot;
        s.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(s);
        ti.SaveAndReimport();
    }

    static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    static Interactable FindInteractable(string name)
    {
        var go = GameObject.Find(name);
        return go != null ? go.GetComponent<Interactable>() : null;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static GameObject Box(GameObject parent, string name, float nx0, float ny0, float nx1, float ny1)
    {
        var go = Child(parent, name);
        Vector2 a = W(nx0, ny0), b = W(nx1, ny1);
        go.transform.position = (a + b) / 2f;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        col.isTrigger = true;
        return go;
    }
}
