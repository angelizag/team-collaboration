using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    [Header("Coins")]
    public static int coins = 0;

    [Header("Movement")]
    public float moveSpeed = 7f;
    public float jumpForce = 8f;
    public float groundDeceleration = 20f;

    [Header("Jump System")]
    public int extraJumpValue = 1;

    [Header("Coyote Time")]
    public float coyoteTime = 0.2f;
    private float coyoteCounter;

    [Header("Jump Buffer")]
    public float jumpBufferTime = 0.15f;
    private float jumpBufferCounter;

    [Header("Health")]
    public int health = 100;
    private Image healthImage;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("Audio")]
    public AudioClip jumpClip;
    public AudioClip hurtClip;

    [Header("Gravity")]
    public float normalGravity = 2f;
    public float fallGravity = 3f;
    public float lowJumpGravity = 1.5f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private AudioSource audioSource;

    private float moveInput;
    private bool isGrounded;
    private int extraJumps;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        audioSource = GetComponent<AudioSource>();

        GameObject healthObj = GameObject.FindWithTag("Health");
        if (healthObj) healthImage = healthObj.GetComponent<Image>();

        extraJumps = extraJumpValue;

        if (Checkpoint.savedPosition != Vector2.zero &&
        Checkpoint.savedScene == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
        {
            transform.position = Checkpoint.savedPosition;
        }
    }

    void Update()
    {
        HandleInput();
        HandleJump();
        HandleGravity();
        Animate();

        if (transform.position.y < -70f)
            TakeDamage(health);
    }

    void FixedUpdate()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundRadius,
            groundLayer
        );

        float targetVelocity = moveInput * moveSpeed;
        float velocityX = rb.linearVelocity.x;

        if (moveInput == 0)
            velocityX = Mathf.MoveTowards(velocityX, 0, groundDeceleration * Time.fixedDeltaTime);
        else
            velocityX = targetVelocity;

        rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y);

        if (isGrounded)
        {
            coyoteCounter = coyoteTime;
            extraJumps = extraJumpValue;
        }
        else
        {
            coyoteCounter -= Time.fixedDeltaTime;
        }
    }

    void HandleInput()
    {
        moveInput = 0;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            moveInput = -1;
            transform.localScale = new Vector3(-1, 1, 1);
        }

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            moveInput = 1;
            transform.localScale = new Vector3(1, 1, 1);
        }
    }

    void HandleJump()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0 && (isGrounded || coyoteCounter > 0))
        {
            Jump();
            jumpBufferCounter = 0;
            coyoteCounter = 0;
        }
        else if (jumpBufferCounter > 0 && extraJumps > 0 && !isGrounded)
        {
            Jump();
            extraJumps--;
            jumpBufferCounter = 0;
        }
    }

    void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        PlaySFX(jumpClip);
    }

    void HandleGravity()
    {
        if (rb.linearVelocity.y < 0)
            rb.gravityScale = fallGravity;
        else if (rb.linearVelocity.y > 0 && !Keyboard.current.spaceKey.isPressed)
            rb.gravityScale = lowJumpGravity;
        else
            rb.gravityScale = normalGravity;
    }

    void Animate()
    {
        if (!anim) return;

        if (!isGrounded)
        {
            anim.Play(rb.linearVelocity.y > 0 ? "Jump" : "Fall");
        }
        else
        {
            anim.Play(Mathf.Abs(moveInput) > 0 ? "Run" : "Idle");
        }
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Orange"))
        {
            extraJumpValue = 2;
            extraJumps = extraJumpValue;
            Destroy(collision.gameObject);
        }

        if (collision.CompareTag("Strawberry"))
        {
            health = Mathf.Min(100, health + 25);
            UpdateHealthUI();
            Destroy(collision.gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Damage"))
            TakeDamage(25);

        if (collision.gameObject.CompareTag("BouncePad"))
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 2);
    }

    void TakeDamage(int dmg)
    {
        health -= dmg;
        PlaySFX(hurtClip);
        UpdateHealthUI();

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

        StartCoroutine(Blink());

        if (health <= 0)
        {
            coins = 0;

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void UpdateHealthUI()
    {
        if (healthImage)
            healthImage.fillAmount = health / 100f;
    }

    IEnumerator Blink()
    {
        if (!sr) yield break;

        sr.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        sr.color = Color.white;
    }

    void PlaySFX(AudioClip clip)
    {
        if (audioSource && clip)
            audioSource.PlayOneShot(clip);
    }

    private void OnDrawGizmosSelected()
    {
        if (!groundCheck) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
    }
}