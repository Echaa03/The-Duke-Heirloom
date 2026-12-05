using System.Collections;
using UnityEngine;

// Pecahan kaca yang ngejar player. Dibikin & diatur oleh MirrorHuntGame.
public class Shard : MonoBehaviour
{
    MirrorHuntGame game;
    Transform target;
    SpriteRenderer sr;
    Collider2D col;
    Vector2 dir;
    float speed, turn, life, age, baseScale;
    bool dying;

    const float FadeIn = 0.5f, FadeOut = 0.6f;

    public void Init(MirrorHuntGame g, Transform player, float spd, float turnDegPerSec, float lifetime)
    {
        game = g; target = player; speed = spd; turn = turnDegPerSec; life = lifetime;
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        baseScale = transform.localScale.x;
        dir = target != null ? ((Vector2)(target.position - transform.position)).normalized : Vector2.down;
        SetAlpha(0f);
    }

    void Update()
    {
        if (dying || game == null) return;
        if (!game.Running) return;              // beku selama textbox / kalah / menang

        age += Time.deltaTime;

        // arahkan pelan-pelan ke player (belokannya dibatasi, jadi bisa dihindari)
        if (target != null)
        {
            Vector2 aim = (Vector2)(target.position + Vector3.up * 0.6f) - (Vector2)transform.position;
            if (aim.sqrMagnitude > 0.0001f)
            {
                float a = Vector2.SignedAngle(dir, aim);
                float step = Mathf.Clamp(a, -turn * Time.deltaTime, turn * Time.deltaTime);
                dir = Quaternion.Euler(0, 0, step) * dir;
            }
        }
        float spd = age < FadeIn ? speed * 0.3f : speed;
        transform.position += (Vector3)(dir * spd * Time.deltaTime);

        // efek melayang & berkilau
        float s = baseScale * (1f + Mathf.Sin(age * 7f) * 0.06f);
        transform.localScale = new Vector3(s, s, 1f);
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 3f) * 12f);

        float alpha = Mathf.Clamp01(age / FadeIn);
        if (age > life - FadeOut) alpha = Mathf.Clamp01((life - age) / FadeOut);
        SetAlpha(alpha * (0.85f + 0.15f * Mathf.Sin(age * 12f)));

        if (age >= life) { game.Forget(this); Destroy(gameObject); }
    }

    void OnTriggerEnter2D(Collider2D other) => TryHit(other);
    void OnTriggerStay2D(Collider2D other) => TryHit(other);

    void TryHit(Collider2D other)
    {
        if (dying || game == null || !game.Running || age < FadeIn) return;
        var rb = other.attachedRigidbody;
        if (rb == null || rb.transform != target) return;
        game.OnShardHit(this);
    }

    public void Shatter()
    {
        if (dying) return;
        dying = true;
        if (col != null) col.enabled = false;
        StartCoroutine(ShatterRoutine());
    }

    IEnumerator ShatterRoutine()
    {
        float t = 0f;
        Vector3 s0 = transform.localScale;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float k = t / 0.25f;
            transform.localScale = s0 * (1f + k * 0.8f);
            SetAlpha(1f - k);
            yield return null;
        }
        game.Forget(this);
        Destroy(gameObject);
    }

    void SetAlpha(float a)
    {
        if (sr == null) return;
        var c = sr.color; c.a = a; sr.color = c;
    }
}
