using UnityEngine;
using UnityEngine.InputSystem;

public class PLayer_movement : MonoBehaviour
{
    public static bool Locked;

    [SerializeField] private float movespeed = 2.5f;
    private Rigidbody2D rb;
    private Vector2 moveinput;

    private Animator anim;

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
        if(anim != null)
        {
            anim.SetBool("isWalking", !Frozen && moveinput.sqrMagnitude > 0.01f);
        }
    }

    public void move(InputAction.CallbackContext context)
    {
        moveinput = context.ReadValue<Vector2>();
    }
}
