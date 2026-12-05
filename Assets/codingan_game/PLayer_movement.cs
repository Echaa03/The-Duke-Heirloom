using UnityEngine;
using UnityEngine.InputSystem;

public class PLayer_movement : MonoBehaviour
{
    public static bool Locked;

    [SerializeField] private float movespeed = 2.5f;
    private Rigidbody2D rb;
    private Vector2 moveinput;

    private Animator anim;

    [Header("Footsteps")]
    // Must match the Name in AudioSoundEffectManager exactly
    private const string FootstepSound = "Walking animation";
    [SerializeField] private float stepInterval = 0.4f;         // seconds between steps
    private float stepTimer;

    bool Frozen => Locked || RPGTextbox.IsOpen;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    void OnDisable() => Locked = false;

    void FixedUpdate()
    {
        rb.linearVelocity = Frozen ? Vector2.zero : moveinput * movespeed;
    }

    void Update()
    {
        bool isWalking = !Frozen && moveinput.sqrMagnitude > 0.01f;

        if (anim != null)
        {
            anim.SetBool("isWalking", isWalking);
        }

        HandleFootsteps(isWalking);
    }

    void HandleFootsteps(bool isWalking)
    {
        if (!isWalking)
        {
            stepTimer = 0f; // first step plays right away when walking starts
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            SoundEffectManager.Play(FootstepSound);
            stepTimer = stepInterval;
        }
    }

    public void move(InputAction.CallbackContext context)
    {
        moveinput = context.ReadValue<Vector2>();
    }
}
