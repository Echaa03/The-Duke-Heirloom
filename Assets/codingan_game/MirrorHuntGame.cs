using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gameplay 3.2 "Mencari cermin".
//   - Pembuka -> 5 detik kemudian shard muncul dan ngejar player.
//   - Kena shard: kesadaran turun + layar berkedip. < 30%: detak jantung + pinggir layar gelap.
//   - Tutup 3 tirai -> kamar makin gelap -> kilau cermin di meja makin jelas.
//   - Meja dengan 3/3 tirai tertutup -> "Pick up the mirror" -> MENANG -> RPGBridge.Finish().
//   - Kesadaran habis -> KALAH -> layar hitam + narasi -> "Try again" (ulang dari awal, tanpa reload scene).
// Semua referensi diisi otomatis lewat menu Tools > Setup Mirror Hunt (3.2).
public class MirrorHuntGame : MonoBehaviour
{
    public enum State { Intro, Playing, Lost, Won }

    [Serializable]
    public class Curtain
    {
        public Interactable trigger;
        public SpriteRenderer closedSprite;
        public Transform spawnPoint;
        [NonSerialized] public bool closed;
    }

    [Header("Referensi (diisi otomatis)")]
    public Transform player;
    public Curtain[] curtains;
    public Interactable desk;
    public SpriteRenderer mirrorSprite;
    public SpriteRenderer glimmerSprite;
    public Sprite shardSprite;
    public AudioClip heartbeatClip;
    [Tooltip("Area lantai (world) buat spawn shard kalau semua tirai udah ketutup.")]
    public Rect floorArea = new Rect(-5.4f, -4.4f, 10.8f, 5.2f);

    [Header("Nama MC ({name})")]
    [Tooltip("Nama variabel Ink yang nyimpen nama MC. Kalau nggak ketemu, pakai Fallback Name.")]
    public string inkNameVariable = "player_name";
    public string fallbackName = "";

    [Header("Kesadaran")]
    public float maxAwareness = 100f;
    public float shardDamage = 20f;
    public float lowThreshold = 30f;
    public float invulnerableTime = 1.2f;
    public string awarenessLabel = "Awareness";

    [Header("Shard")]
    public float introDelay = 0.6f;
    public float firstShardDelay = 5f;
    public float spawnInterval = 3.5f;
    public float spawnIntervalAllClosed = 5f;
    public int maxShards = 3;
    public float shardSpeed = 1.1f;
    public float shardTurnSpeed = 140f;
    public float shardLifetime = 9f;
    public float shardScale = 1f;

    [Header("Efek tiap tirai ditutup (index = jumlah tirai tertutup)")]
    public float[] darkness = { 0f, 0.18f, 0.32f, 0.45f };
    public float[] glimmerAlpha = { 0f, 0.35f, 0.7f, 1f };
    public float[] mirrorAlpha = { 0f, 0f, 0.35f, 1f };

    [Header("Dialog")]
    [TextArea(2, 4)] public string[] introLines = { "Okay. Think. If the mirror came with me, it has to be somewhere in this room." };
    [TextArea(2, 4)] public string[] shardAppearLines = { "Did the glass just… move?", "Whatever those are, I shouldn't let them touch me." };
    [TextArea(2, 4)] public string[] lowAwarenessLines = { "Stop. I'm {name}. I'm a law student. I'm—" };
    [TextArea(2, 4)] public string lossNarration = "<i>{name}… who was {name}, again?</i>";
    public string tryAgainOption = "Try again";
    [TextArea(2, 4)] public string[] curtain1Lines = { "...Whatever's out there, I don't want it looking back at me." };
    [TextArea(2, 4)] public string[] curtain2Lines = { };
    [TextArea(2, 4)] public string[] curtain3Lines = { "That's all of them.", "...So why can I still feel something watching me?" };
    [TextArea(2, 4)] public string[] desk0Lines = { "Just a lamp and dust. ...It has to be somewhere." };
    [TextArea(2, 4)] public string[] desk1Lines =
    {
        "<i>(She reaches out. Her hand closes on nothing.)</i>",
        "There's something here... but my hand went right through it.",
        "Like a reflection without the thing. ...Is it too bright in here?"
    };
    [TextArea(2, 4)] public string[] desk2Lines =
    {
        "<i>(Her fingertips brush something cold, then it fades.)</i>",
        "I almost felt it this time. Cold, like glass.",
        "Just a little darker."
    };
    public string pickUpOption = "Pick up the mirror";
    [TextArea(2, 4)] public string[] winLines = { "...There you are." };

    // ---------------- runtime ----------------
    public State CurrentState { get; private set; }
    public bool Running => CurrentState == State.Playing && !RPGTextbox.IsOpen;

    float awareness;
    int closedCount;
    float invulnUntil;
    bool lowTriggered, shardIntroDone, firstHitDone;
    Vector3 playerStart;
    Rigidbody2D playerRb;
    SpriteRenderer playerSr;
    readonly List<Shard> shards = new List<Shard>();
    Coroutine director;

    // visual
    SpriteRenderer darkOverlay;
    float darkTarget, glimTarget, mirTarget, glimCurrent;
    Image barFill, vignette, flash, fade;
    AudioSource heartbeat;
    static Sprite white;

    // ================= lifecycle =================

    void Start()
    {
        RPGTextbox.PlayerName = ResolveName();
        awareness = maxAwareness;

        if (player != null)
        {
            playerStart = player.position;
            playerRb = player.GetComponent<Rigidbody2D>();
            playerSr = player.GetComponent<SpriteRenderer>();
        }

        if (desk != null) desk.handler = _ => OnDesk();
        else Debug.LogWarning("[MirrorHunt] 'Desk' kosong. Jalanin Tools > Setup Mirror Hunt (3.2) lagi.");
        int linked = 0;
        foreach (var c in curtains)
        {
            var cc = c;
            if (cc.trigger != null) { cc.trigger.handler = _ => OnCurtain(cc); linked++; }
            if (cc.closedSprite != null) cc.closedSprite.enabled = false;
        }
        Debug.Log($"[MirrorHunt] siap. Tirai tersambung: {linked}/{curtains.Length}.");

        BuildVisuals();
        ApplyStage(true);
        UpdateBar();
        StartCoroutine(IntroRoutine());
    }

    string ResolveName()
    {
        object v = string.IsNullOrEmpty(inkNameVariable) ? null : RPGBridge.GetInkVariable(inkNameVariable);
        string s = v != null ? v.ToString() : "";
        return string.IsNullOrWhiteSpace(s) ? fallbackName : s;
    }

    IEnumerator IntroRoutine()
    {
        CurrentState = State.Intro;
        yield return new WaitForSeconds(introDelay);
        yield return Say(introLines);
        CurrentState = State.Playing;
        director = StartCoroutine(ShardDirector());
    }

    void Update()
    {
        // transisi halus kegelapan & kilau cermin
        if (darkOverlay != null)
        {
            var c = darkOverlay.color;
            c.a = Mathf.MoveTowards(c.a, darkTarget, Time.deltaTime * 0.6f);
            darkOverlay.color = c;
        }
        if (glimmerSprite != null)
        {
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            glimCurrent = Mathf.MoveTowards(glimCurrent, glimTarget, Time.deltaTime);
            var c = glimmerSprite.color;
            c.a = glimCurrent * pulse;
            glimmerSprite.color = c;
            float s = 1f + 0.12f * Mathf.Sin(Time.time * 4f);
            glimmerSprite.transform.localScale = new Vector3(s, s, 1f);
        }
        if (mirrorSprite != null)
        {
            var c = mirrorSprite.color;
            c.a = Mathf.MoveTowards(c.a, mirTarget, Time.deltaTime);
            mirrorSprite.color = c;
        }

        // pinggir layar gelap (berdenyut ikut detak jantung) waktu kesadaran rendah
        if (vignette != null)
        {
            float target = 0f;
            if (lowTriggered && CurrentState == State.Playing)
            {
                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI / 0.9f)), 8f);
                float depth = 1f - Mathf.Clamp01(awareness / lowThreshold);
                target = 0.55f + 0.3f * depth + 0.15f * beat;
            }
            var c = vignette.color;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 1.5f);
            vignette.color = c;
        }
    }

    void LateUpdate()
    {
        // overlay gelap selalu nutup kamera
        var cam = Camera.main;
        if (darkOverlay != null && cam != null)
        {
            var p = cam.transform.position;
            darkOverlay.transform.position = new Vector3(p.x, p.y, 0f);
            float h = cam.orthographicSize * 2f + 2f;
            darkOverlay.transform.localScale = new Vector3(h * cam.aspect + 2f, h, 1f);
        }
    }

    // ================= shard =================

    IEnumerator ShardDirector()
    {
        yield return WaitGameTime(firstShardDelay);
        if (CurrentState != State.Playing) yield break;

        SpawnShard();
        if (!shardIntroDone)
        {
            shardIntroDone = true;
            yield return WaitGameTime(0.9f);
            yield return Say(shardAppearLines);
        }

        while (CurrentState == State.Playing)
        {
            yield return WaitGameTime(closedCount >= curtains.Length ? spawnIntervalAllClosed : spawnInterval);
            if (CurrentState != State.Playing) yield break;
            if (shards.Count < maxShards) SpawnShard();
        }
    }

    // nunggu waktu "main" (nggak dihitung selama textbox kebuka)
    IEnumerator WaitGameTime(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (CurrentState != State.Playing) yield break;
            if (!RPGTextbox.IsOpen) t += Time.deltaTime;
            yield return null;
        }
    }

    void SpawnShard()
    {
        if (shardSprite == null || player == null) return;

        // keluar dari jendela yang tirainya masih kebuka. Kalau semua ketutup, muncul dari pinggir lantai.
        var open = new List<Transform>();
        foreach (var c in curtains) if (!c.closed && c.spawnPoint != null) open.Add(c.spawnPoint);

        Vector3 pos;
        if (open.Count > 0) pos = open[UnityEngine.Random.Range(0, open.Count)].position;
        else pos = RandomEdgePoint();

        var go = new GameObject("Shard");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * shardScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shardSprite;
        sr.sortingOrder = 45;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.22f / Mathf.Max(shardScale, 0.01f);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var sh = go.AddComponent<Shard>();
        sh.Init(this, player, shardSpeed, shardTurnSpeed, shardLifetime);
        shards.Add(sh);
    }

    Vector3 RandomEdgePoint()
    {
        Vector3 best = new Vector3(floorArea.xMin, floorArea.yMax);
        for (int i = 0; i < 8; i++)
        {
            Vector3 p;
            switch (UnityEngine.Random.Range(0, 3))
            {
                case 0: p = new Vector3(floorArea.xMin, UnityEngine.Random.Range(floorArea.yMin, floorArea.yMax)); break;
                case 1: p = new Vector3(floorArea.xMax, UnityEngine.Random.Range(floorArea.yMin, floorArea.yMax)); break;
                default: p = new Vector3(UnityEngine.Random.Range(floorArea.xMin, floorArea.xMax), floorArea.yMax); break;
            }
            best = p;
            if (Vector2.Distance(p, player.position) > 3f) break;
        }
        return best;
    }

    public void Forget(Shard s) => shards.Remove(s);

    void ClearShards()
    {
        foreach (var s in shards) if (s != null) Destroy(s.gameObject);
        shards.Clear();
    }

    public void OnShardHit(Shard s)
    {
        if (CurrentState != State.Playing || Time.time < invulnUntil) return;
        invulnUntil = Time.time + invulnerableTime;
        s.Shatter();

        awareness = Mathf.Max(0f, awareness - shardDamage);
        UpdateBar();
        StartCoroutine(Flicker(!firstHitDone));
        firstHitDone = true;
        StartCoroutine(BlinkPlayer());

        if (awareness <= 0f)
        {
            StartCoroutine(LoseRoutine());
        }
        else if (awareness < lowThreshold && !lowTriggered)
        {
            lowTriggered = true;
            if (heartbeat != null && heartbeatClip != null) heartbeat.Play();
            StartCoroutine(Say(lowAwarenessLines));
        }
    }

    // ================= tirai & meja =================

    void OnCurtain(Curtain c)
    {
        Debug.Log($"[MirrorHunt] tirai di-interact (state: {CurrentState}, sudah tertutup: {c.closed})");
        if (c.closed || CurrentState == State.Lost || CurrentState == State.Won) return;
        c.closed = true;
        if (c.closedSprite != null) c.closedSprite.enabled = true;
        else Debug.LogWarning("[MirrorHunt] sprite tirai tertutup kosong.");
        if (c.trigger != null) c.trigger.canInteract = false;
        closedCount++;
        ApplyStage(false);

        string[] lines = closedCount == 1 ? curtain1Lines : closedCount == 2 ? curtain2Lines : closedCount >= curtains.Length ? curtain3Lines : null;
        if (lines != null && lines.Length > 0) StartCoroutine(Say(lines));
    }

    void OnDesk()
    {
        if (CurrentState != State.Playing) return;
        if (closedCount >= curtains.Length)
        {
            RPGTextbox.Instance.ShowChoice("", "", new[] { pickUpOption }, _ => StartCoroutine(WinRoutine()));
            return;
        }
        string[] lines = closedCount == 0 ? desk0Lines : closedCount == 1 ? desk1Lines : desk2Lines;
        StartCoroutine(Say(lines));
    }

    void ApplyStage(bool instant)
    {
        int i = Mathf.Clamp(closedCount, 0, 3);
        darkTarget = Get(darkness, i);
        glimTarget = Get(glimmerAlpha, i);
        mirTarget = Get(mirrorAlpha, i);
        if (instant)
        {
            if (darkOverlay != null) { var c = darkOverlay.color; c.a = darkTarget; darkOverlay.color = c; }
            glimCurrent = glimTarget;
            if (mirrorSprite != null) { var c = mirrorSprite.color; c.a = mirTarget; mirrorSprite.color = c; }
        }
    }

    static float Get(float[] a, int i) => a == null || a.Length == 0 ? 0f : a[Mathf.Clamp(i, 0, a.Length - 1)];

    // ================= menang / kalah =================

    IEnumerator WinRoutine()
    {
        CurrentState = State.Won;
        PLayer_movement.Locked = true;
        StopDirector();
        ClearShards();
        lowTriggered = false;
        if (heartbeat != null) heartbeat.Stop();

        if (mirrorSprite != null) { var c = mirrorSprite.color; c.a = 1f; mirrorSprite.color = c; }
        yield return Say(winLines);
        if (mirrorSprite != null) mirrorSprite.enabled = false;
        if (glimmerSprite != null) glimmerSprite.enabled = false;
        yield return new WaitForSeconds(0.4f);

        Debug.Log("[MirrorHunt] GAMEPLAY END -> lanjut 3.3");
        PLayer_movement.Locked = false;
        RPGBridge.Finish();
    }

    IEnumerator LoseRoutine()
    {
        CurrentState = State.Lost;
        PLayer_movement.Locked = true;
        StopDirector();
        ClearShards();

        yield return FadeTo(1f, 1.5f);
        if (heartbeat != null) heartbeat.Stop();
        lowTriggered = false;

        bool chosen = false;
        RPGTextbox.Instance.ShowChoice("", lossNarration, new[] { tryAgainOption }, _ => chosen = true);
        while (!chosen) yield return null;

        ResetRun();
        yield return FadeTo(0f, 1f);
        PLayer_movement.Locked = false;
        CurrentState = State.Playing;
        director = StartCoroutine(ShardDirector());
    }

    void ResetRun()
    {
        awareness = maxAwareness;
        UpdateBar();
        invulnUntil = 0f;
        lowTriggered = false;
        firstHitDone = false;
        closedCount = 0;
        foreach (var c in curtains)
        {
            c.closed = false;
            if (c.closedSprite != null) c.closedSprite.enabled = false;
            if (c.trigger != null) { c.trigger.canInteract = true; c.trigger.ResetUsed(); }
        }
        ApplyStage(true);
        if (vignette != null) vignette.color = new Color(0, 0, 0, 0);
        if (player != null)
        {
            player.position = playerStart;
            if (playerRb != null) playerRb.linearVelocity = Vector2.zero;
        }
    }

    void StopDirector()
    {
        if (director != null) StopCoroutine(director);
        director = null;
    }

    // ================= efek =================

    IEnumerator Say(string[] lines)
    {
        if (lines == null || lines.Length == 0 || RPGTextbox.Instance == null) yield break;
        while (RPGTextbox.IsOpen) yield return null;     // tunggu textbox lain selesai
        bool done = false;
        RPGTextbox.Instance.Show("", lines, () => done = true);
        while (!done) yield return null;
    }

    IEnumerator Flicker(bool strong)
    {
        if (flash == null) yield break;
        if (strong)
        {
            var seq = new (Color c, float t)[]
            {
                (new Color(0,0,0,0.85f), 0.06f), (Color.clear, 0.05f),
                (new Color(1,1,1,0.55f), 0.05f), (Color.clear, 0.07f),
                (new Color(0,0,0,0.7f), 0.08f), (Color.clear, 0.04f),
                (new Color(0.6f,0.3f,0.8f,0.35f), 0.1f), (Color.clear, 0f),
            };
            foreach (var s in seq) { flash.color = s.c; yield return new WaitForSeconds(s.t); }
        }
        else
        {
            flash.color = new Color(0.6f, 0.3f, 0.8f, 0.45f);
            yield return new WaitForSeconds(0.07f);
            flash.color = new Color(0, 0, 0, 0.5f);
            yield return new WaitForSeconds(0.05f);
            flash.color = Color.clear;
        }
    }

    IEnumerator BlinkPlayer()
    {
        if (playerSr == null) yield break;
        float end = Time.time + invulnerableTime;
        while (Time.time < end)
        {
            playerSr.enabled = !playerSr.enabled;
            yield return new WaitForSeconds(0.08f);
        }
        playerSr.enabled = true;
    }

    IEnumerator FadeTo(float a, float dur)
    {
        if (fade == null) yield break;
        float start = fade.color.a, t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            fade.color = new Color(0, 0, 0, Mathf.Lerp(start, a, t / dur));
            yield return null;
        }
        fade.color = new Color(0, 0, 0, a);
    }

    void UpdateBar()
    {
        if (barFill == null) return;
        float r = Mathf.Clamp01(awareness / maxAwareness);
        var rt = barFill.rectTransform;
        rt.anchorMax = new Vector2(r, 1f);
        barFill.color = Color.Lerp(new Color32(170, 40, 60, 255), new Color32(150, 110, 200, 255), r);
    }

    // ================= bikin visual lewat kode =================

    void BuildVisuals()
    {
        if (white == null)
        {
            var tex = new Texture2D(4, 4);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px); tex.Apply();
            white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        // overlay gelap di dunia (di atas kamar & player, di bawah shard & kilau)
        var dGo = new GameObject("RoomDarkness");
        dGo.transform.SetParent(transform, false);
        darkOverlay = dGo.AddComponent<SpriteRenderer>();
        darkOverlay.sprite = white;
        darkOverlay.color = new Color(0.03f, 0.02f, 0.08f, 0f);
        darkOverlay.sortingOrder = 40;

        // audio detak jantung
        heartbeat = gameObject.AddComponent<AudioSource>();
        heartbeat.clip = heartbeatClip;
        heartbeat.loop = true;
        heartbeat.playOnAwake = false;
        heartbeat.volume = 0.9f;

        // UI
        var cGo = new GameObject("MirrorHuntUI", typeof(RectTransform));
        cGo.transform.SetParent(transform, false);
        var canvas = cGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90; // di bawah textbox (100)
        var scaler = cGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        vignette = FullScreen("Vignette", cGo.transform, MakeVignette());
        vignette.color = new Color(0, 0, 0, 0);
        flash = FullScreen("Flash", cGo.transform, null);
        flash.color = Color.clear;

        // bar kesadaran (kiri atas)
        var frame = UIRect("AwarenessBar", cGo.transform, new Vector2(0, 1), new Vector2(60, -60), new Vector2(420, 34));
        var fImg = frame.gameObject.AddComponent<Image>();
        fImg.color = new Color32(30, 24, 40, 200);
        var ol = frame.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color32(202, 186, 135, 255);
        ol.effectDistance = new Vector2(3, -3);

        var fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(frame, false);
        var frt = (RectTransform)fill.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(4, 4); frt.offsetMax = new Vector2(-4, -4);
        barFill = fill.AddComponent<Image>();

        var lGo = new GameObject("Label", typeof(RectTransform));
        lGo.transform.SetParent(frame, false);
        var lrt = (RectTransform)lGo.transform;
        lrt.anchorMin = new Vector2(0, 1); lrt.anchorMax = new Vector2(1, 1);
        lrt.pivot = new Vector2(0, 0);
        lrt.anchoredPosition = new Vector2(0, 6);
        lrt.sizeDelta = new Vector2(0, 40);
        var label = lGo.AddComponent<TextMeshProUGUI>();
        if (RPGTextbox.Instance != null && RPGTextbox.Instance.font != null) label.font = RPGTextbox.Instance.font;
        label.text = awarenessLabel;
        label.fontSize = 32;
        label.color = new Color32(240, 228, 200, 255);
        label.raycastTarget = false;

        // fade hitam paling atas (textbox tetap di atasnya karena canvas-nya 100)
        fade = FullScreen("Fade", cGo.transform, null);
        fade.color = new Color(0, 0, 0, 0);
    }

    static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image FullScreen(string name, Transform parent, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    static Sprite MakeVignette()
    {
        const int N = 128;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.2f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                px[y * N + x] = new Color(0.02f, 0f, 0.04f, a);
            }
        tex.SetPixels(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }
}
