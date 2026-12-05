using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;

// Menu: Tools > Setup Interactions
// 1. Nambahin Interactable ke semua trigger bernama "Interact_Xxx" atau "Interact" (anak furnitur)
//    + isi teks placeholder (yang udah lo isi sendiri NGGAK ditimpa).
// 2. Nambahin PlayerInteract ke Player (tanda "!" di atas kepala).
// 3. Bikin object RPG_Textbox (pakai "textbox (After Isekaid).png" + font Cormorant).
public static class InteractionSetup
{
    const string ExclaimPath = "Assets/UI Assets/RPG/Exclaim.png";
    const string BoxPath     = "Assets/UI Assets/textbox (After Isekaid).png";
    const string FontPath    = "Assets/TextMesh Pro/Fonts/CormorantGaramond-SemiBold SDF.asset";

    // teks placeholder, ganti sendiri di Inspector
    static readonly Dictionary<string, string[]> Defaults = new Dictionary<string, string[]>
    {
        { "Kasur",    new[] { "Kasurnya empuk sekali... jauh lebih nyaman dari kasur di kosku dulu.", "Tapi tetap saja, ini bukan kamarku." } },
        { "Meja",     new[] { "Ada secangkir teh di atas meja. Sudah dingin.", "Seseorang menyiapkannya untukku... tapi siapa?" } },
        { "Jendela",  new[] { "Cahaya pagi masuk lewat kaca jendela.", "Pemandangan di luar sana sama sekali bukan kota yang kukenal." } },
        { "Kursi",    new[] { "Kursi berlapis kain putih dengan ukiran emas. Mewah sekali." } },
        { "Lampu",    new[] { "Lampu berdiri dengan kap berwarna krem." } },
        { "Sofa",     new[] { "Sofa panjang dengan bantalan empuk.", "Tempat yang pas untuk membaca sambil menghangatkan diri." } },
        { "Meja_Sofa",new[] { "Ada buku bersampul emas dan secangkir teh di atas meja kecil ini." } },
        { "Armchair", new[] { "Kursi santai yang empuk, menghadap ke meja." } },
        { "Perapian", new[] { "Apinya masih menyala hangat.", "Siapa yang menyalakannya sebelum aku bangun?" } },
    };

    [MenuItem("Tools/Setup Interactions")]
    public static void Setup()
    {
        // ---------- sprite tanda seru ----------
        var ti = AssetImporter.GetAtPath(ExclaimPath) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 22f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }
        var exclaim = AssetDatabase.LoadAssetAtPath<Sprite>(ExclaimPath);

        // ---------- textbox ----------
        var bti = AssetImporter.GetAtPath(BoxPath) as TextureImporter;
        if (bti != null && bti.textureType != TextureImporterType.Sprite)
        {
            bti.textureType = TextureImporterType.Sprite;
            bti.SaveAndReimport();
        }
        var tb = Object.FindFirstObjectByType<RPGTextbox>();
        if (tb == null)
        {
            var go = new GameObject("RPG_Textbox");
            Undo.RegisterCreatedObjectUndo(go, "Setup Interactions");
            tb = go.AddComponent<RPGTextbox>();
        }
        Undo.RecordObject(tb, "Setup Interactions");
        tb.boxSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BoxPath);
        tb.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        EditorUtility.SetDirty(tb);

        // ---------- player ----------
        var mover = Object.FindFirstObjectByType<PLayer_movement>();
        if (mover == null)
        {
            EditorUtility.DisplayDialog("Setup Interactions", "Player (PLayer_movement) nggak ketemu di scene.", "OK");
            return;
        }
        var p = mover.gameObject;
        var pi = p.GetComponent<PlayerInteract>();
        if (pi == null) pi = Undo.AddComponent<PlayerInteract>(p);
        Undo.RecordObject(pi, "Setup Interactions");
        pi.promptSprite = exclaim;
        EditorUtility.SetDirty(pi);
        if (p.GetComponent<Collider2D>() == null)
        {
            var cap = Undo.AddComponent<CapsuleCollider2D>(p);
            cap.direction = CapsuleDirection2D.Horizontal;
            cap.size = new Vector2(1.45f, 0.8f);
            cap.offset = new Vector2(0f, 0.4f);
        }

        // ---------- interactable ----------
        int count = 0;
        foreach (var col in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!col.isTrigger) continue;
            string key = null;
            if (col.name.StartsWith("Interact_")) key = col.name.Substring("Interact_".Length);
            else if (col.name == "Interact" && col.transform.parent != null) key = col.transform.parent.name;
            if (key == null) continue;

            var it = col.GetComponent<Interactable>();
            if (it == null) it = Undo.AddComponent<Interactable>(col.gameObject);
            Undo.RecordObject(it, "Setup Interactions");
            bool kosong = it.lines == null || it.lines.Length == 0 || (it.lines.Length == 1 && it.lines[0] == "...");
            if (kosong) it.lines = DefaultFor(key);
            EditorUtility.SetDirty(it);
            count++;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(p.scene);
        Debug.Log($"Setup Interactions selesai: {count} objek interaktif. Jangan lupa Ctrl+S.");
    }

    static string[] DefaultFor(string key)
    {
        if (Defaults.TryGetValue(key, out var l)) return (string[])l.Clone();
        // Jendela_3 -> Jendela, Kursi_Kiri -> Kursi, Armchair_Kanan -> Armchair
        string baseKey = Regex.Replace(key, @"_(\d+|Kiri|Kanan)$", "");
        if (Defaults.TryGetValue(baseKey, out l)) return (string[])l.Clone();
        return new[] { "..." };
    }
}
