using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Menu: Tools > Setup RPG Bedroom
// Nyusun kamar dari sprite terpisah di folder Bedroom/:
//   - Bedroom_BG (tembok + lantai + karpet + tanaman, tanpa furnitur)
//   - 4 Jendela, Kasur, Meja, 2 Kursi meja, Lampu, Sofa, Meja sofa, 2 Armchair, Perapian (+ api animasi)
// Tiap furnitur punya collider padat + child "Interact" (trigger) buat interaksi nanti.
// Urutan gambar ngikutin posisi Y (yang lebih bawah digambar di depan).
// Aman dijalanin berkali-kali, bisa di-Undo (Ctrl+Z).
public static class BedroomRPGSetup
{
    const string Dir = "Assets/background/2D RPG assets/Bedroom/";
    const float PPU = 12.4f;          // pixel art 218x124 -> tinggi 10 unit (pas kamera size 5)
    const float PX = 1f / PPU;
    const int RoomW = 218, RoomH = 124;

    // koordinat pixel (0,0 = kiri atas kamar) -> posisi world
    static Vector2 W(float nx, float ny) => new Vector2((nx - RoomW / 2f) * PX, (RoomH / 2f - ny) * PX);

    struct Item
    {
        public string name, sprite; public int x, y;        // posisi kiri-atas sprite (pixel)
        public RectInt solid; public int order; public bool ySort;
        public Item(string n, string s, int x, int y, int sx0, int sy0, int sx1, int sy1, int order = 0, bool ySort = true)
        { name = n; sprite = s; this.x = x; this.y = y; solid = new RectInt(sx0, sy0, sx1 - sx0, sy1 - sy0); this.order = order; this.ySort = ySort; }
    }

    static readonly Item[] Items =
    {
        new Item("Kasur",        "Bed",         3,  72,   3, 74,  42, 98),
        new Item("Meja",         "Desk",        31, 45,  31, 52,  45, 60),
        new Item("Kursi_Kiri",   "Chair_L",     16, 42,  17, 50,  29, 61),
        new Item("Kursi_Kanan",  "Chair_R",     46, 42,  47, 50,  59, 61),
        new Item("Lampu",        "Lamp",         5, 46,   6, 69,  13, 72),
        new Item("Sofa",         "Sofa",       119, 58, 119, 60, 149, 76),
        new Item("Meja_Sofa",    "CoffeeTable",123, 79, 123, 82, 145, 90),
        new Item("Armchair_Kiri","Chair_L",    105, 75, 106, 84, 118, 94),
        new Item("Armchair_Kanan","Chair_R",   149, 75, 150, 84, 162, 94),
        new Item("Perapian",     "Fireplace",  195, 58, 195, 60, 215,100, -5, false),
    };

    const int TriggerPad = 4; // jarak (pixel) player boleh interaksi dari furnitur

    [MenuItem("Tools/Setup RPG Bedroom")]
    public static void Setup()
    {
        // ---------- 1. import setting semua sprite ----------
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir.TrimEnd('/') }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            bool isBG = path.EndsWith("Bedroom_BG.png");
            ConfigureSprite(path, isBG ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f));
        }

        // ---------- 2. urutan gambar berdasarkan Y ----------
        SetupYSorting();

        // ---------- 3. bersihin versi lama ----------
        foreach (var n in new[] { "Room", "Bedroom" })
        {
            var old = GameObject.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        var root = new GameObject("Bedroom");
        Undo.RegisterCreatedObjectUndo(root, "Setup RPG Bedroom");

        // background
        var bg = new GameObject("Background");
        bg.transform.SetParent(root.transform, false);
        var bgsr = bg.AddComponent<SpriteRenderer>();
        bgsr.sprite = Load("Bedroom_BG");
        bgsr.sortingOrder = -100;

        // tembok
        var walls = Child(root, "Walls");
        Box(walls, "Wall_Top",    -10, -10, 230,  52, false);
        Box(walls, "Wall_Bottom", -10, 117, 230, 140, false); // pintu masih ketutup
        Box(walls, "Wall_Left",   -10, -10,   3, 140, false);
        Box(walls, "Wall_Right",  215, -10, 230, 140, false);

        // jendela (4 buah: 2 di atas meja, 2 di atas sofa). slot lain = tembok polos di BG
        var winRoot = Child(root, "Jendela");
        var winSprite = Load("Window");
        int[] slots = { 0, 1, 4, 5 };
        for (int i = 0; i < slots.Length; i++)
        {
            int x = 9 + 26 * slots[i];
            var go = Child(winRoot, "Jendela_" + (i + 1));
            go.transform.position = W(x + 9f, 52f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = winSprite;
            sr.sortingOrder = -90;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            Box(go, "Interact", x, 52, x + 18, 57, true);
        }

        // furnitur
        var furnRoot = Child(root, "Furniture");
        foreach (var it in Items)
        {
            var spr = Load(it.sprite);
            var go = Child(furnRoot, it.name);
            float w = spr.rect.width, h = spr.rect.height;
            go.transform.position = W(it.x + w / 2f, it.y + h);   // pivot = tengah bawah

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = it.order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            var s = it.solid;
            Box(go, "Solid", s.xMin, s.yMin, s.xMax, s.yMax, false);
            Box(go, "Interact", s.xMin - TriggerPad, Mathf.Max(52, s.yMin - TriggerPad),
                                s.xMax + TriggerPad, s.yMax + TriggerPad, true);

            if (it.name == "Perapian")
            {
                var fire = Child(go, "Api");
                fire.transform.position = W(it.x + 5 + 3.5f, it.y + h);
                var fsr = fire.AddComponent<SpriteRenderer>();
                fsr.sortingOrder = it.order + 1;
                fsr.spriteSortPoint = SpriteSortPoint.Pivot;
                var fb = fire.AddComponent<SpriteFlipbook>();
                fb.frames = new[] { Load("Fire_0"), Load("Fire_1"), Load("Fire_2") };
                fb.fps = 8f;
                fsr.sprite = fb.frames[0];
            }
        }

        // ---------- 4. Player ----------
        var mover = Object.FindFirstObjectByType<PLayer_movement>();
        if (mover != null)
        {
            var p = mover.gameObject;
            Undo.RecordObject(p.transform, "Setup RPG Bedroom");
            p.transform.localScale = new Vector3(0.38f, 0.38f, 1f);
            p.transform.position = W(96, 110);

            var psr = p.GetComponent<SpriteRenderer>();
            if (psr != null)
            {
                Undo.RecordObject(psr, "Setup RPG Bedroom");
                psr.sortingOrder = 0;
                psr.spriteSortPoint = SpriteSortPoint.Pivot;
            }
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Undo.RecordObject(rb, "Setup RPG Bedroom");
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
            if (p.GetComponent<Collider2D>() == null)
            {
                var cap = Undo.AddComponent<CapsuleCollider2D>(p);
                cap.direction = CapsuleDirection2D.Horizontal;
                cap.size = new Vector2(1.45f, 0.8f);
                cap.offset = new Vector2(0f, 0.4f);
            }
        }

        // ---------- 5. kamera ----------
        var cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam, "Setup RPG Bedroom");
            cam.orthographicSize = 5f;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("RPG Bedroom siap. Jangan lupa Ctrl+S.");
    }

    // ---------------- helper ----------------

    static void ConfigureSprite(string path, Vector2 pivot)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = PPU;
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

    static void SetupYSorting()
    {
        // URP 2D: Renderer2D -> Transparency Sort Mode = Custom Axis (0,1,0)
        var rd = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Renderer2D.asset");
        if (rd != null)
        {
            var so = new SerializedObject(rd);
            var mode = so.FindProperty("m_TransparencySortMode");
            var axis = so.FindProperty("m_TransparencySortAxis");
            if (mode != null && axis != null)
            {
                mode.intValue = (int)TransparencySortMode.CustomAxis;
                axis.vector3Value = new Vector3(0f, 1f, 0f);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(rd);
                AssetDatabase.SaveAssets();
                return;
            }
        }
        // fallback (built-in renderer)
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);
    }

    static Sprite Load(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
        if (s == null) Debug.LogError("Sprite nggak ketemu: " + Dir + name + ".png");
        return s;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    // collider di koordinat pixel kamar (x0,y0)-(x1,y1)
    static void Box(GameObject parent, string name, float nx0, float ny0, float nx1, float ny1, bool trigger)
    {
        var go = Child(parent, name);
        Vector2 a = W(nx0, ny0), b = W(nx1, ny1);
        go.transform.position = (a + b) / 2f;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        col.isTrigger = trigger;
    }
}
