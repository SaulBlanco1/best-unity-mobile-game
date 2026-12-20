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
    private bool hasGroundedState;
    private Sprite idleSprite;
    private Sprite[] walkFrames;
    private Sprite[] jumpFrames;
    private float walkAnimationTime;
    private float landingAnimationTime;

    public bool IsDead => isDead;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        idleSprite = Resources.Load<Sprite>("PlayerSprites/GamerPlayerIdle");
        walkFrames = LoadAnimationFrames("Walk");
        jumpFrames = LoadAnimationFrames("Jump");

        if (idleSprite == null)
        {
            Debug.LogError("Missing player idle sprite at Resources/PlayerSprites/GamerPlayerIdle.");
        }
        else
        {
            spriteRenderer.sprite = idleSprite;
        }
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
        bool wasGrounded = isGrounded;
        isGrounded = Physics2D.OverlapCircle(
            transform.position + Vector3.down * 0.68f,
            0.12f,
            Physics2D.DefaultRaycastLayers);

        if (hasGroundedState && !wasGrounded && isGrounded)
        {
            landingAnimationTime = 0.12f;
        }

        hasGroundedState = true;
        UpdateSpriteAnimation();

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

    private static Sprite[] LoadAnimationFrames(string animationName)
    {
        Sprite[] frames = new Sprite[4];
        for (int i = 0; i < frames.Length; i++)
        {
            string resourcePath = $"PlayerSprites/GamerPlayer{animationName}_{i}";
            frames[i] = Resources.Load<Sprite>(resourcePath);
            if (frames[i] == null)
            {
                Debug.LogError($"Missing player animation sprite at Resources/{resourcePath}.");
            }
        }

        return frames;
    }

    private void UpdateSpriteAnimation()
    {
        if (idleSprite == null || !AreFramesAvailable(walkFrames) || !AreFramesAvailable(jumpFrames))
        {
            return;
        }

        if (!isGrounded)
        {
            landingAnimationTime = 0f;
            spriteRenderer.sprite = body.linearVelocity.y > 0f ? jumpFrames[1] : jumpFrames[2];
            return;
        }

        if (jumpQueued)
        {
            spriteRenderer.sprite = jumpFrames[0];
            return;
        }

        if (landingAnimationTime > 0f)
        {
            landingAnimationTime = Mathf.Max(0f, landingAnimationTime - Time.deltaTime);
            spriteRenderer.sprite = jumpFrames[3];
            return;
        }

        if (Mathf.Abs(horizontalInput) > 0.01f)
        {
            walkAnimationTime += Time.deltaTime;
            int frame = Mathf.FloorToInt(walkAnimationTime * 8f) % walkFrames.Length;
            spriteRenderer.sprite = walkFrames[frame];
            return;
        }

        walkAnimationTime = 0f;
        spriteRenderer.sprite = idleSprite;
    }

    private static bool AreFramesAvailable(Sprite[] frames)
    {
        if (frames == null)
        {
            return false;
        }

        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] == null)
            {
                return false;
            }
        }

        return true;
    }
}
