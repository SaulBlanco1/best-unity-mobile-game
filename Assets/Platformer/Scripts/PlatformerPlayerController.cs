using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class PlatformerPlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpSpeed = 12f;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private LevelController levelController;

    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private float horizontalInput;
    private bool jumpQueued;
    private bool isGrounded;
    private bool isDead;

    public bool IsDead => isDead;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (isDead || Time.timeScale == 0f)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        horizontalInput = 0f;

        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed)
            {
                horizontalInput -= 1f;
            }

            if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
            {
                horizontalInput += 1f;
            }

            jumpQueued |= keyboard.spaceKey.wasPressedThisFrame
                || keyboard.wKey.wasPressedThisFrame
                || keyboard.upArrowKey.wasPressedThisFrame;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            horizontalInput += gamepad.leftStick.ReadValue().x;
            jumpQueued |= gamepad.buttonSouth.wasPressedThisFrame;
        }

        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);
        isGrounded = Physics2D.OverlapCircle(
            transform.position + Vector3.down * 0.68f,
            0.12f,
            Physics2D.defaultRaycastLayers);

        if (transform.position.y < -9f)
        {
            Die();
        }
    }

    private void FixedUpdate()
    {
        if (isDead || Time.timeScale == 0f)
        {
            return;
        }

        body.linearVelocity = new Vector2(horizontalInput * moveSpeed, body.linearVelocity.y);

        if (horizontalInput != 0f)
        {
            spriteRenderer.flipX = horizontalInput < 0f;
        }

        if (jumpQueued && isGrounded)
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpSpeed);
        }

        jumpQueued = false;
    }

    public void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        jumpQueued = false;
        body.linearVelocity = Vector2.zero;
        spriteRenderer.color = new Color(1f, 0.35f, 0.4f);
        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        body.position = spawnPoint.position;
        body.linearVelocity = Vector2.zero;
        spriteRenderer.color = Color.white;
        isDead = false;
        levelController.RegisterDeath();
    }
}
