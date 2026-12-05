using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Textbox sederhana buat scene RPG. UI-nya dibikin otomatis lewat kode.
// Lanjut baris: E / Space / Enter / klik kiri. Selama terbuka, player nggak bisa jalan.
// Bisa juga nampilin pilihan (ShowChoice). Tulisan {name} otomatis diganti PlayerName.
public class RPGTextbox : MonoBehaviour
{
    public static RPGTextbox Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.isOpen;
    public static int LastCloseFrame { get; private set; } = -1;   // biar tombol E nggak "nembus" ke interaksi lain
    public static string PlayerName = "";

    [Header("Tampilan")]
    public Sprite boxSprite;               // textbox (After Isekaid).png
    public TMP_FontAsset font;             // CormorantGaramond SDF
    public Color textColor = new Color32(70, 55, 45, 255);
    public Color nameColor = new Color32(240, 228, 200, 255);
    public float textSize = 46f;

    [Header("Pilihan")]
    public Color optionColor = new Color32(46, 54, 84, 235);
    public Color optionSelectedColor = new Color32(92, 78, 40, 245);
    public Color optionTextColor = new Color32(240, 228, 200, 255);

    [Header("Efek ketik")]
    public float charsPerSecond = 45f;

    GameObject panel;
    RectTransform optionRoot;
    TMP_Text nameText, bodyText, hint;
    string[] lines;
    int index;
    Action onDone;
    Action<int> onChoose;
    bool isOpen, typing, choosing;
    int openedFrame, selected;
    readonly List<Image> optionImages = new List<Image>();
    Coroutine typeRoutine;

    void Awake()
    {
        Instance = this;
        Build();
        panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static string Format(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        string n = string.IsNullOrEmpty(PlayerName) ? "…" : PlayerName;
        return s.Replace("{name}", n);
    }

    // ================= UI =================

    void Build()
    {
        var canvasGo = new GameObject("RPGTextboxCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("Box", typeof(RectTransform));
        panel.transform.SetParent(canvasGo.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(1605, 305);
        rt.anchoredPosition = new Vector2(0, 30);
        var img = panel.AddComponent<Image>();
        img.sprite = boxSprite;
        if (boxSprite == null) img.color = new Color32(238, 228, 205, 240);

        nameText = MakeText("Name", panel.transform, new Vector2(40, -6), new Vector2(310, 62), 34f, nameColor);
        nameText.alignment = TextAlignmentOptions.Center;
        nameText.fontStyle = FontStyles.Bold;

        bodyText = MakeText("Body", panel.transform, new Vector2(60, -88), new Vector2(1605 - 120, 190), textSize, textColor);
        bodyText.alignment = TextAlignmentOptions.TopLeft;

        hint = MakeText("Hint", panel.transform, new Vector2(1605 - 130, -255), new Vector2(100, 40), 28f, textColor);
        hint.alignment = TextAlignmentOptions.Right;
        hint.text = "[E]";

        // tempat tombol pilihan (di atas kanan textbox)
        var oGo = new GameObject("Options", typeof(RectTransform));
        oGo.transform.SetParent(panel.transform, false);
        optionRoot = (RectTransform)oGo.transform;
        optionRoot.anchorMin = optionRoot.anchorMax = new Vector2(1f, 1f);
        optionRoot.pivot = new Vector2(1f, 0f);
        optionRoot.anchoredPosition = new Vector2(-60, 20);
        optionRoot.sizeDelta = new Vector2(560, 0);
    }

    TMP_Text MakeText(string name, Transform parent, Vector2 topLeft, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeft;
        rt.sizeDelta = size;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = fontSize;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    void ClearOptions()
    {
        foreach (Transform c in optionRoot) Destroy(c.gameObject);
        optionImages.Clear();
    }

    void BuildOptions(string[] options)
    {
        ClearOptions();
        const float h = 70f, gap = 14f;
        for (int i = 0; i < options.Length; i++)
        {
            var go = new GameObject("Option" + i, typeof(RectTransform));
            go.transform.SetParent(optionRoot, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(560, h);
            rt.anchoredPosition = new Vector2(0, (options.Length - 1 - i) * (h + gap));
            var im = go.AddComponent<Image>();
            im.color = optionColor;
            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color32(202, 170, 110, 255);
            ol.effectDistance = new Vector2(3, -3);
            optionImages.Add(im);

            var t = MakeText("Text", go.transform, new Vector2(0, 0), new Vector2(560, h), 38f, optionTextColor);
            var trt = (RectTransform)t.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.pivot = new Vector2(0.5f, 0.5f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            t.alignment = TextAlignmentOptions.Center;
            t.text = Format(options[i]);
        }
        Highlight(0);
    }

    void Highlight(int i)
    {
        selected = Mathf.Clamp(i, 0, optionImages.Count - 1);
        for (int k = 0; k < optionImages.Count; k++)
            optionImages[k].color = k == selected ? optionSelectedColor : optionColor;
    }

    // ================= API =================

    public void Show(string speaker, string[] newLines, Action done = null)
    {
        if (newLines == null || newLines.Length == 0) { done?.Invoke(); return; }
        choosing = false;
        onChoose = null;
        pendingOptions = null;
        ClearOptions();
        lines = newLines;
        index = 0;
        onDone = done;
        Open(speaker);
        StartLine();
    }

    // Tampilkan pilihan. prompt boleh kosong. Hasil: index pilihan.
    public void ShowChoice(string speaker, string prompt, string[] options, Action<int> chosen)
    {
        lines = new[] { prompt ?? "" };
        index = 0;
        onDone = null;
        onChoose = chosen;
        choosing = true;
        ClearOptions();
        pendingOptions = options;   // harus diset sebelum StartLine (prompt kosong langsung selesai)
        Open(speaker);
        StartLine();
    }

    string[] pendingOptions;

    void Open(string speaker)
    {
        nameText.text = Format(speaker ?? "");
        panel.SetActive(true);
        isOpen = true;
        openedFrame = Time.frameCount;
    }

    void StartLine()
    {
        if (typeRoutine != null) StopCoroutine(typeRoutine);
        typeRoutine = StartCoroutine(TypeLine(Format(lines[index])));
    }

    IEnumerator TypeLine(string line)
    {
        typing = true;
        hint.enabled = false;
        bodyText.text = line;
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        float shown = 0f;
        while (bodyText.maxVisibleCharacters < total)
        {
            shown += charsPerSecond * Time.unscaledDeltaTime;
            bodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
            yield return null;
        }
        FinishTyping();
    }

    void FinishTyping()
    {
        if (typeRoutine != null) StopCoroutine(typeRoutine);
        typeRoutine = null;
        bodyText.maxVisibleCharacters = int.MaxValue;
        typing = false;
        if (choosing && pendingOptions != null)
        {
            BuildOptions(pendingOptions);
            pendingOptions = null;
            hint.enabled = false;
        }
        else hint.enabled = !choosing;
    }

    void Update()
    {
        if (!isOpen) return;
        if (hint.enabled) hint.alpha = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        if (Time.frameCount == openedFrame) return;

        if (choosing && !typing && optionImages.Count > 0)
        {
            HandleChoiceInput();
            return;
        }

        if (!PressedNext()) return;
        if (typing) { FinishTyping(); return; }

        index++;
        if (index < lines.Length) StartLine();
        else Close();
    }

    void HandleChoiceInput()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k != null)
        {
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Highlight(selected - 1);
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Highlight(selected + 1);
        }
        // hover & klik mouse (nggak butuh EventSystem)
        if (m != null)
        {
            Vector2 mp = m.position.ReadValue();
            for (int i = 0; i < optionImages.Count; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(optionImages[i].rectTransform, mp, null))
                {
                    if (i != selected) Highlight(i);
                    if (m.leftButton.wasPressedThisFrame) { Choose(i); return; }
                }
            }
        }
        var g = Gamepad.current;
        bool confirm = (k != null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) ||
                       (g != null && g.buttonSouth.wasPressedThisFrame);
        if (confirm) Choose(selected);
    }

    void Choose(int i)
    {
        var cb = onChoose;
        onChoose = null;
        choosing = false;
        ClearOptions();
        Close();
        cb?.Invoke(i);
    }

    void Close()
    {
        panel.SetActive(false);
        isOpen = false;
        LastCloseFrame = Time.frameCount;
        var cb = onDone;
        onDone = null;
        cb?.Invoke();
    }

    static bool PressedNext()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        return (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) ||
               (m != null && m.leftButton.wasPressedThisFrame) ||
               (g != null && g.buttonSouth.wasPressedThisFrame);
    }
}
