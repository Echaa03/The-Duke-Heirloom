using UnityEngine;
using UnityEngine.InputSystem;

public class PLayer_movement : MonoBehaviour
{
    [SerializeField] private float movespeed = 2.5f;
    private Rigidbody2D rb;
    private Vector2 moveinput;

    private Animator anim;
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    void FixedUpdate()
    {
        rb.linearVelocity= moveinput * movespeed;
    }

    void Update()
    {
        if(anim != null)
        {
            anim.SetBool("isWalking", moveinput.sqrMagnitude > 0.01f);
        }
    }

    public void move(InputAction.CallbackContext context)
    {
        moveinput = context.ReadValue<Vector2>();
    }
}
