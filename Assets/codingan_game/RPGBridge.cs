using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Jembatan antara scene dialogue (Ink) dan scene gameplay RPG.
//
// Cara kerja:
//   1. Di Ink tulis tag  #rpg: NamaSceneRPG  di ujung sebuah baris.
//   2. Setelah baris itu di-klik, layar fade hitam, Canvas + Camera dialogue
//      disembunyikan, lalu scene RPG di-load SECARA ADDITIVE (scene dialogue
//      tetap hidup di belakang, jadi posisi cerita Ink tidak hilang).
//   3. Dari script game lo, panggil  RPGBridge.Finish();  kalau gameplay selesai.
//   4. Scene RPG di-unload, dialogue muncul lagi dan Ink lanjut ke baris berikutnya.
//
// Taruh script ini di GameObject KOSONG sendiri di scene dialogue (jangan di Canvas).
public class RPGBridge : MonoBehaviour
{
    public static RPGBridge Instance { get; private set; }

    [Header("Disembunyikan selama RPG jalan")]
    [Tooltip("Isi dengan Camera dan Canvas dari scene dialogue.\nJANGAN masukkan EventSystem atau GameObject RPGBridge ini sendiri.")]
    public GameObject[] hideWhileRPG;

    [Header("Transisi")]
    public float fadeDuration = 0.5f;
    public Color fadeColor = Color.black;

    // true selama transisi / selama RPG jalan -> klik dialogue diblok
    public bool BlocksDialogue { get; private set; }
    public bool InRPG => rpgScene.IsValid();

    DialogueManager dialogue;
    Scene vnScene;
    Scene rpgScene;
    CanvasGroup fade;
    bool busy;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        buildfade();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ================= dipanggil dari SCRIPT GAME RPG lo =================

    // Panggil ini kalau gameplay RPG selesai -> balik ke dialogue
    public static void Finish()
    {
        if (Instance == null)
        {
            Debug.Log("[RPGBridge] Finish() dipanggil, tapi scene dialogue tidak ada (lagi test scene RPG sendirian ya?).");
            return;
        }
        Instance.finish();
    }

    // Opsional: kirim hasil gameplay ke Ink sebelum Finish().
    // Variabelnya HARUS sudah dideklarasikan di Ink, contoh:  VAR rpg_found_key = false
    public static void SetInkVariable(string name, object value)
    {
        if (Instance == null || Instance.dialogue == null)
        {
            Debug.Log("[RPGBridge] SetInkVariable('" + name + "') diabaikan, scene dialogue tidak ada.");
            return;
        }
        Instance.dialogue.SetInkVariable(name, value);
    }

    // Baca variabel Ink dari scene RPG (null kalau scene dialogue nggak ada / variabel nggak ada)
    public static object GetInkVariable(string name)
    {
        if (Instance == null || Instance.dialogue == null) return null;
        return Instance.dialogue.GetInkVariable(name);
    }

    // ================= dipanggil dari DialogueManager =================

    public void Enter(string sceneName, DialogueManager from)
    {
        if (busy || InRPG)
            return;
        StartCoroutine(enterroutine(sceneName, from));
    }

    IEnumerator enterroutine(string sceneName, DialogueManager from)
    {
        busy = true;
        BlocksDialogue = true;
        dialogue = from;
        vnScene = gameObject.scene;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("[RPGBridge] Scene '" + sceneName + "' tidak ketemu. Sudah dimasukkan ke Build Profiles > Scene List belum? Cerita lanjut tanpa RPG.");
            busy = false;
            BlocksDialogue = false;
            dialogue.ResumeFromRPG();
            yield break;
        }

        yield return fadeto(1f);

        setvn(false);

        yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        rpgScene = SceneManager.GetSceneByName(sceneName);
        SceneManager.SetActiveScene(rpgScene); // Instantiate() di game lo masuk ke scene RPG

        yield return fadeto(0f);
        busy = false;
    }

    void finish()
    {
        if (busy || !InRPG)
            return;
        StartCoroutine(exitroutine());
    }

    IEnumerator exitroutine()
    {
        busy = true;

        yield return fadeto(1f);

        SceneManager.SetActiveScene(vnScene);
        yield return SceneManager.UnloadSceneAsync(rpgScene);
        rpgScene = default;

        setvn(true);
        dialogue.ResumeFromRPG(); // baris berikutnya disiapkan selagi layar masih hitam

        yield return fadeto(0f);

        busy = false;
        BlocksDialogue = false;   // baru sekarang teks mulai diketik & bisa di-klik
    }

    // ================= helper =================

    void setvn(bool visible)
    {
        if (hideWhileRPG == null || hideWhileRPG.Length == 0)
            Debug.LogWarning("[RPGBridge] 'Hide While RPG' masih kosong, dialogue bakal numpuk di atas RPG.");

        foreach (GameObject go in hideWhileRPG)
        {
            if (go == null || go == gameObject)
                continue;
            go.SetActive(visible);
        }
    }

    void buildfade()
    {
        // overlay hitam sendiri, di luar Canvas dialogue (karena Canvas itu ikut disembunyikan)
        var go = new GameObject("RPGBridge_Fade", typeof(Canvas), typeof(CanvasGroup), typeof(Image));
        go.transform.SetParent(transform, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000; // selalu paling atas, termasuk di atas UI scene RPG

        var img = go.GetComponent<Image>();
        img.color = fadeColor;
        img.raycastTarget = false;

        fade = go.GetComponent<CanvasGroup>();
        fade.alpha = 0f;
        fade.interactable = false;
        fade.blocksRaycasts = false;
    }

    IEnumerator fadeto(float target)
    {
        float start = fade.alpha;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        fade.alpha = target;
    }
}
