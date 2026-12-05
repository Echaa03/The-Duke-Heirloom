using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Taruh di GameObject kosong di scene RPG (misal "SceneIntro").
// Waktu scene mulai, langsung nampilin textbox dengan baris-baris di bawah.
public class RPGSceneIntro : MonoBehaviour
{
    [Tooltip("Nama di tab textbox. Kosongin kalau monolog batin MC.")]
    public string speaker = "";

    [TextArea(2, 4)]
    public string[] lines =
    {
        "Okay. Think. If the mirror came with me, it has to be somewhere in this room."
    };

    [Tooltip("Tunggu dulu sebelum textbox muncul (biar fade-in dari RPGBridge selesai).")]
    public float delay = 0.6f;

    [Tooltip("Dipanggil setelah textbox pembuka ditutup (opsional).")]
    public UnityEvent onFinished;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(delay);
        if (RPGTextbox.Instance != null && lines != null && lines.Length > 0)
            RPGTextbox.Instance.Show(speaker, lines, () => onFinished?.Invoke());
    }
}
