using Unity.Hierarchy;
using UnityEngine;
using UnityEngine.InputSystem;

public class PLayer_movement : MonoBehaviour
{
    private float movespeed = 5f;
    private Rigidbody2D rb;
    private Vector2 moveinput; 
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        rb.velocity= moveinput * movespeed;
    }

    public void move(InputAction.CallbackContext context)
    {
        moveinput = context.ReadValue<Vector2>();
    }
}
