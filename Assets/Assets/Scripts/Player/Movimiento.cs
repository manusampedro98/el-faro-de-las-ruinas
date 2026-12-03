using UnityEngine;
using UnityEngine.InputSystem;

public class Movimiento : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float fuerzaSalto = 7f;
    [SerializeField, Min(1f)] private float fallGravityMultiplier = 1f;
    private float baseGravityScale;

    [Header("Referencias")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject shieldObject;

    [Header("Chequeo del suelo")]
    [SerializeField] public Transform objetoChequeadorSuelo;
    [SerializeField] public float radioDeChequeo = 0.1f;
    [SerializeField] public LayerMask capaSuelo;
    [SerializeField] private LayerMask walkableBodies;
    private Collider2D bodyCollider;
    private ContactFilter2D supportFilter;
    private readonly RaycastHit2D[] supportHits = new RaycastHit2D[4];

    [Header("Animator Param Names (DEBEN coincidir EXACTO)")]
    [SerializeField] private string blockParam = "Block";
    [SerializeField] private string onGroundParam = "onGround";
    [SerializeField] private string verticalParam = "Vertical";
    [SerializeField] private string horizontalParam = "Horizontal";

    [Header("Estado")]
    [SerializeField] private Vector2 moveInput;
    [SerializeField] private bool isGrounded;
    [SerializeField] private bool isBlocking;
    [SerializeField] private RadarObjetos radio;

    [Header("Input")]
    [SerializeField] private string moveActionName = "Move";

    [Header("Margen de salto")]
    [SerializeField] private float coyoteTime;
    [SerializeField] private float jumpBuffer;
    private float lastGrounded = float.NegativeInfinity;
    private float jumpRequested = float.NegativeInfinity;
    private bool waitingToLeaveGround;
    public bool IsBlocking => isBlocking;
    public bool FacesLeft => moveInput.x < -.01f || Mathf.Abs(moveInput.x) <= .01f && spriteRenderer.flipX;

    public void SuspendInput()
    {
        moveInput = Vector2.zero;
        jumpRequested = float.NegativeInfinity;
        lastGrounded = float.NegativeInfinity;
        waitingToLeaveGround = false;
        isBlocking = false;
        if (shieldObject) shieldObject.SetActive(false);
        if (animator) animator.SetBool(blockParam, false);
    }

    [SerializeField] private float attackRecovery;
    private float attackReadyAt;
    public event System.Action AttackStarted;

    private PlayerInput playerInput;
    private InputAction moveAction;

    private void Awake()
    {
        CacheReferences();
        SetupInitialState();
        SetupMoveActionHook();
    }

    private void OnDestroy()
    {
        UnhookMoveAction();
    }

    private void CacheReferences()
    {
        bodyCollider = GetComponent<Collider2D>();
        supportFilter.SetLayerMask(walkableBodies);
        supportFilter.useTriggers = false;
        if (rb == null)
        {
            rb = GetComponent<Rigidbody2D>();
        }
        baseGravityScale = rb.gravityScale;

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (!radio)
        {
            radio = GetComponentInChildren<RadarObjetos>();
        }
    }

    private void SetupInitialState()
    {
        if (shieldObject)
        {
            shieldObject.SetActive(false);
        }

        isBlocking = false;

        if (animator)
        {
            animator.SetBool(blockParam, false);
        }
    }

    private void SetupMoveActionHook()
    {
        playerInput = GetComponent<PlayerInput>();

        if (playerInput != null && playerInput.actions != null)
        {
            moveAction = playerInput.actions.FindAction(moveActionName, true);

            if (moveAction != null)
            {
                moveAction.performed += OnMoveAction;
                moveAction.canceled += OnMoveAction;
            }
        }
    }

    private void UnhookMoveAction()
    {
        if (moveAction != null)
        {
            moveAction.performed -= OnMoveAction;
            moveAction.canceled -= OnMoveAction;
        }
    }

    private void OnMoveAction(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnInteract(InputValue value)
    {
        if (!value.isPressed)
        {
            return;
        }

        if (radio == null || radio.Objetivo == null)
        {
            return;
        }

        int npcLayer = LayerMask.NameToLayer("NPC");

        if (radio.Objetivo.gameObject.layer == npcLayer)
        {
            return;
        }

        Puerta puerta = radio.Objetivo.GetComponentInParent<Puerta>();

        if (puerta != null)
        {
            PlayerInventory inv = GetComponent<PlayerInventory>();
            puerta.TryOpen(inv);
            return;
        }

        Destroy(radio.Objetivo.gameObject);
    }

    public void OnDialogo(InputValue value)
    {
        if (!value.isPressed)
        {
            return;
        }

        if (radio == null || radio.Objetivo == null)
        {
            return;
        }

        int npcLayer = LayerMask.NameToLayer("NPC");

        if (radio.Objetivo.gameObject.layer == npcLayer)
        {
            NPCQuest npc = radio.Objetivo.GetComponentInParent<NPCQuest>();

            if (npc != null)
            {
                npc.Interact();
            }
        }
    }

    public void OnJump(InputValue value)
    {
        if (!value.isPressed)
        {
            return;
        }

        if (isBlocking)
        {
            return;
        }

        jumpRequested = Time.time;
        TryJump();
    }

    public void OnAttack(InputValue value)
    {
        if (!value.isPressed)
        {
            return;
        }

        if (isBlocking)
        {
            return;
        }

        if (Time.time < attackReadyAt) return;

        if (animator != null) animator.SetTrigger("Attack");
        attackReadyAt = Time.time + attackRecovery;
        AttackStarted?.Invoke();
    }

    public void OnBlock(InputValue value)
    {
        isBlocking = value.isPressed;

        if (shieldObject)
        {
            shieldObject.SetActive(isBlocking);
        }

        if (animator)
        {
            animator.SetBool(blockParam, isBlocking);
        }

        if (isBlocking && isGrounded)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (animator)
            {
                animator.SetFloat(horizontalParam, 0f);
            }
        }
    }

    private void Update()
    {
        UpdateGroundCheck();
        if (!isGrounded) waitingToLeaveGround = false;
        if (isGrounded && !waitingToLeaveGround) lastGrounded = Time.time;
        TryJump();
        UpdateAnimatorVerticalAndGround();
        UpdateFlip();
        UpdateAnimatorHorizontal();
    }

    private void TryJump()
    {
        if (isBlocking || waitingToLeaveGround || Time.time - jumpRequested > jumpBuffer ||
            !isGrounded && Time.time - lastGrounded > coyoteTime)
            return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, fuerzaSalto);
        jumpRequested = float.NegativeInfinity;
        lastGrounded = float.NegativeInfinity;
        waitingToLeaveGround = true;
    }

    private void UpdateGroundCheck()
    {
        if (objetoChequeadorSuelo != null && capaSuelo.value != 0)
        {
            isGrounded = Physics2D.OverlapCircle(
                objetoChequeadorSuelo.position,
                radioDeChequeo,
                capaSuelo
            ) || HasBodySupport();
        }
        else
        {
            isGrounded = true;
        }
    }

    private bool HasBodySupport()
    {
        if (walkableBodies.value == 0 || !bodyCollider || rb.linearVelocity.y > .18f)
            return false;

        Bounds bounds = bodyCollider.bounds;
        Vector2 foot = new Vector2(bounds.center.x, bounds.min.y + .10f);
        float offset = bounds.extents.x * .46f;
        return HasSupportBelow(foot) || HasSupportBelow(foot + Vector2.left * offset) ||
            HasSupportBelow(foot + Vector2.right * offset);
    }

    private bool HasSupportBelow(Vector2 foot)
    {
        int hits = Physics2D.Raycast(foot, Vector2.down, supportFilter, supportHits, .18f);
        for (int i = 0; i < hits; i++)
            if (supportHits[i].fraction > 0 && supportHits[i].normal.y > .67f) return true;
        return false;
    }

    private void UpdateAnimatorVerticalAndGround()
    {
        if (animator != null)
        {
            animator.SetBool(onGroundParam, isGrounded);
            animator.SetFloat(verticalParam, rb != null ? rb.linearVelocity.y : 0f);
        }
    }

    private void UpdateFlip()
    {
        float horizontal = moveInput.x;

        if (!(isBlocking && isGrounded))
        {
            if (horizontal > 0.01f)
            {
                spriteRenderer.flipX = false;
            }
            else if (horizontal < -0.01f)
            {
                spriteRenderer.flipX = true;
            }
        }
    }

    private void UpdateAnimatorHorizontal()
    {
        if (animator != null)
        {
            float horizontal = moveInput.x;
            float hForAnim = (isBlocking && isGrounded) ? 0f : Mathf.Abs(horizontal);

            animator.SetFloat(horizontalParam, hForAnim);
        }
    }

    private void FixedUpdate()
    {
        if (fallGravityMultiplier > 1f)
            rb.gravityScale = rb.linearVelocity.y < 0f ? baseGravityScale * fallGravityMultiplier : baseGravityScale;

        if (isBlocking && isGrounded)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(moveInput.x * speed, rb.linearVelocity.y);
    }

    private void OnDrawGizmosSelected()
    {
        if (objetoChequeadorSuelo == null)
        {
            return;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(objetoChequeadorSuelo.position, radioDeChequeo);
    }
}
