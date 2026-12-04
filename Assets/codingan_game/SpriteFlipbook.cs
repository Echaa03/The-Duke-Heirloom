using UnityEngine;

// Animasi sprite sederhana tanpa Animator (dipakai buat api perapian).
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 8f;

    SpriteRenderer sr;
    float t;
    int i;

    void Awake() => sr = GetComponent<SpriteRenderer>();

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        t += Time.deltaTime;
        if (t >= 1f / fps)
        {
            t = 0f;
            i = (i + 1) % frames.Length;
            sr.sprite = frames[i];
        }
    }
}
