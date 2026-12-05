using System;
using UnityEngine;
using UnityEngine.Events;

// Taruh di object yang punya Collider2D "Is Trigger" (contoh: Interact_Kasur).
// Waktu player masuk area trigger, muncul tanda (!) di atas kepala player.
// Tekan E -> textbox muncul dan nampilin "lines" satu per satu.
public class Interactable : MonoBehaviour
{
    [Tooltip("Nama di tab textbox. Kosongin kalau ini monolog batin MC.")]
    public string speaker = "";

    [TextArea(2, 4)]
    public string[] lines = { "..." };

    [Tooltip("Matikan kalau objek ini sementara nggak boleh di-interact.")]
    public bool canInteract = true;

    [Tooltip("Kalau dicentang, cuma bisa di-interact sekali.")]
    public bool onlyOnce = false;

    [Header("Event (opsional)")]
    public UnityEvent onInteract;   // dipanggil pas player tekan E
    public UnityEvent onFinished;   // dipanggil pas textbox ditutup

    // Kalau diisi dari script lain (misal MirrorHuntGame), ini yang dipanggil, bukan "lines".
    [NonSerialized] public Action<Interactable> handler;

    bool used;

    public bool Available => canInteract && isActiveAndEnabled && !(onlyOnce && used);

    public void ResetUsed() => used = false;

    public void Interact()
    {
        if (!Available) return;
        used = true;
        onInteract?.Invoke();

        if (handler != null) { handler(this); return; }

        if (lines != null && lines.Length > 0 && RPGTextbox.Instance != null)
            RPGTextbox.Instance.Show(speaker, lines, () => onFinished?.Invoke());
        else
            onFinished?.Invoke();
    }
}
