#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Tools > Duke Heirloom > Set Up Mirror
// bikin object MirrorView di Canvas scene dialogue, di bawah textbox
public static class MirrorSetup
{
    const string spritePath = "Assets/background/hand mirror.png";
    const float tinggiCermin = 820f;

    [MenuItem("Tools/Duke Heirloom/Set Up Mirror")]
    static void setup()
    {
        var dialogue = Object.FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
        if (dialogue == null || dialogue.DialogueText == null)
        {
            EditorUtility.DisplayDialog("Mirror", "DialogueManager gak ketemu, buka scene dialogue dulu", "OK");
            return;
        }

        Transform canvas = dialogue.DialogueText.GetComponentInParent<Canvas>(true).rootCanvas.transform;

        // cari textbox (anak langsung canvas yg isinya dialogue text)
        Transform textbox = dialogue.DialogueText.transform;
        while (textbox.parent != null && textbox.parent != canvas)
            textbox = textbox.parent;

        // kalo udah ada, hapus dulu biar gak dobel
        Transform lama = canvas.Find("MirrorView");
        if (lama != null)
            Undo.DestroyObjectImmediate(lama.gameObject);

        // holder full screen
        var holder = new GameObject("MirrorView", typeof(RectTransform), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(holder, "Set Up Mirror");
        holder.transform.SetParent(canvas, false);
        fullscreen(holder.GetComponent<RectTransform>());
        holder.transform.SetSiblingIndex(textbox.GetSiblingIndex()); // textbox tetep paling depan

        // layer hitam transparan biar fokus ke cermin
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(holder.transform, false);
        fullscreen(dim.GetComponent<RectTransform>());
        dim.GetComponent<Image>().color = new Color(0, 0, 0, 0.35f);
        dim.GetComponent<Image>().raycastTarget = false;

        // cerminnya
        var mirror = new GameObject("Mirror", typeof(RectTransform), typeof(Image));
        mirror.transform.SetParent(holder.transform, false);
        var img = mirror.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        img.preserveAspect = true;
        img.raycastTarget = false;

        var rt = mirror.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, 60); // agak naik biar gak ketutup textbox

        if (img.sprite != null)
        {
            Vector2 ukuran = img.sprite.rect.size;
            rt.sizeDelta = new Vector2(ukuran.x / ukuran.y * tinggiCermin, tinggiCermin);
        }
        else
        {
            rt.sizeDelta = new Vector2(500, tinggiCermin);
            Debug.LogWarning("sprite '" + spritePath + "' gak ketemu, cek Texture Type nya udah Sprite (2D and UI) belum");
        }

        var view = holder.AddComponent<MirrorView>();
        view.group = holder.GetComponent<CanvasGroup>();
        view.mirror = rt;

        holder.GetComponent<CanvasGroup>().alpha = 0;
        holder.GetComponent<CanvasGroup>().blocksRaycasts = false;

        Selection.activeGameObject = holder;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(holder.scene);
        Debug.Log("MirrorView udah dibikin, jangan lupa save scene");
    }

    static void fullscreen(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
#endif
