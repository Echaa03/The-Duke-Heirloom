using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Taruh di Player (butuh Rigidbody2D + Collider2D).
// Nyari Interactable terdekat yang lagi di-overlap, munculin tanda (!), tekan E buat interaksi.
public class PlayerInteract : MonoBehaviour
{
    public Sprite promptSprite;
    [Tooltip("Jarak tanda (!) dari ujung atas kepala (unit).")]
    public float promptGap = 0.08f;

    readonly List<Interactable> inRange = new List<Interactable>();
    Interactable current;
    SpriteRenderer body;
    Transform prompt;
    SpriteRenderer promptSr;
    float popT;

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        var go = new GameObject("InteractPrompt");
        prompt = go.transform;
        promptSr = go.AddComponent<SpriteRenderer>();
        promptSr.sprite = promptSprite;
        promptSr.sortingOrder = 100;
        go.SetActive(false);
    }

    void OnDestroy()
    {
        if (prompt != null) Destroy(prompt.gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var i = other.GetComponent<Interactable>();
        if (i != null && !inRange.Contains(i)) inRange.Add(i);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var i = other.GetComponent<Interactable>();
        if (i != null) inRange.Remove(i);
    }

    void Update()
    {
        inRange.RemoveAll(i => i == null);

        // pilih yang paling dekat ke kaki player
        current = null;
        float best = float.MaxValue;
        Vector2 feet = transform.position;
        foreach (var i in inRange)
        {
            if (!i.Available) continue;
            var col = i.GetComponent<Collider2D>();
            float d = col != null ? Vector2.Distance(col.ClosestPoint(feet), feet) : Vector2.Distance(i.transform.position, feet);
            if (d < best) { best = d; current = i; }
        }

        bool blocked = RPGTextbox.IsOpen || PLayer_movement.Locked;
        bool show = current != null && !blocked;
        if (show != prompt.gameObject.activeSelf)
        {
            prompt.gameObject.SetActive(show);
            popT = 0f;
        }

        if (current != null && !blocked && Time.frameCount != RPGTextbox.LastCloseFrame && PressedInteract())
            current.Interact();
    }

    void LateUpdate()
    {
        if (!prompt.gameObject.activeSelf) return;
        float top = body != null ? body.bounds.max.y : transform.position.y + 2f;
        float bob = Mathf.Sin(Time.time * 6f) * 0.04f;
        prompt.position = new Vector3(transform.position.x, top + promptGap + bob, 0f);

        // efek "pop" waktu muncul
        popT = Mathf.Min(1f, popT + Time.deltaTime / 0.12f);
        float s = popT < 1f ? Mathf.Lerp(0.3f, 1.15f, popT) : 1f;
        prompt.localScale = new Vector3(s, s, 1f);
    }

    static bool PressedInteract()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && k.eKey.wasPressedThisFrame) ||
               (g != null && g.buttonSouth.wasPressedThisFrame);
    }
}
