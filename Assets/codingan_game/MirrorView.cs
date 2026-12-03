using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// cermin buat scene MC ngaca, BG tetep yang lagi aktif
// di ink: #mirror: show  /  #mirror: hide
public class MirrorView : MonoBehaviour
{
    public static MirrorView instance;

    public CanvasGroup group;
    public RectTransform mirror;   // parent cermin yg digerakin
    public Image reflection;       // muka MC di kaca (boleh kosong)

    public float speed = 0.4f;
    public float naik = 120f;      // seberapa jauh cermin naik dari bawah
    public bool goyang = true;

    Vector2 posAwal;
    bool muncul = false;

    void Awake()
    {
        instance = this;
        posAwal = mirror.anchoredPosition;
        group.alpha = 0;
        group.blocksRaycasts = false;
    }

    void Update()
    {
        // goyang dikit biar kayak dipegang tangan
        if (muncul && goyang)
        {
            float y = Mathf.Sin(Time.time * 1.5f) * 5f;
            mirror.anchoredPosition = posAwal + new Vector2(0, y);
        }
    }

    public bool handletag(string key, string value)
    {
        if (key != "mirror")
            return false;

        string v = value.Trim().ToLower();
        if (v == "show")
            show();
        else if (v == "hide")
            hide();
        else
            Debug.LogWarning("#mirror: '" + value + "' gak ada, pake show / hide");

        return true;
    }

    public void show()
    {
        StopAllCoroutines();
        StartCoroutine(fade(true));
    }

    public void hide()
    {
        if (group.alpha == 0)
            return;

        StopAllCoroutines();
        StartCoroutine(fade(false));
    }

    public void gantiMuka(Sprite muka)
    {
        if (reflection == null) return;
        reflection.sprite = muka;
        reflection.enabled = muka != null;
    }

    IEnumerator fade(bool masuk)
    {
        muncul = false;

        float awal = group.alpha;
        float akhir = masuk ? 1 : 0;
        Vector2 bawah = posAwal - new Vector2(0, naik);

        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / speed;
            float k = Mathf.SmoothStep(0, 1, t);

            group.alpha = Mathf.Lerp(awal, akhir, k);
            if (masuk)
                mirror.anchoredPosition = Vector2.Lerp(bawah, posAwal, k);
            else
                mirror.anchoredPosition = Vector2.Lerp(posAwal, bawah, k);

            yield return null;
        }

        mirror.anchoredPosition = posAwal;
        muncul = masuk;
    }
}
