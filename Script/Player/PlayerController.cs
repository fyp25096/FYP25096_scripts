using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AttackCombo {
    FIRST, SECOND, THIRD
}

public class PlayerController : MonoBehaviour, IDamageable
{
    public static PlayerController Instance { get; private set; }

    [Header("Running")]
    public Vector2 moveInput;
    [SerializeField] private float moveSpeed;
    public bool isFacingRight = true;


    [Header("Jumping")]
    public bool isJumping = false;
    public float initialJumpForce;
    public AnimationCurve jumpForceCurve;

    public float maxJumpHoldTime;
    public float jumpTime;
    public bool isHoldingJump = false;

    public float coyoteTime;
    public float coyoteTimeCounter;

    public float jumpBufferTime;
    public float jumpBufferCounter;


    [Header("Dashing")]
    public bool isDashing = false;
    public float dashForce;

    public float maxDashTime;
    public float dashTime;

    public float dashCD;
    public float dashCDCounter;  // start when dash pressed

    public float dashBufferTime;
    public float dashBufferTimeCounter;


    [Header("Attacking")]
    public bool isAttacking = false;
    public AttackCombo nextAttack = AttackCombo.FIRST;
    [SerializeField] private AttackHitBox attackHitBox;
    [SerializeField] private CinemachineImpulseSource attackCameraImpulseSource;
    [SerializeField] private float attackCameraShakeForce;

    public int attackInAirCounter;
    public int attackInAirLimit;
    
    public float attackCD1;
    public float attackCD2;
    public float attackCD3;
    public float attackCDCounter;  // start when attack pressed

    public float attackComboCD;
    public float attackComboCDCounter;  // start when attack ends

    public float attackBufferTime;
    public float attackBufferCounter;

    private Coroutine attackingCoroutine = null;


    [Header("Damaged")]
    public bool isDamaged = false;
    public int playerHP;
    public int maxPlayerHP;
    public float invincibleTime;
    public float invincibleTimeCounter;


    [Header("Build Mode")]
    public bool isBuilding = false;
    [SerializeField] private float buildingTimeScale = 0.1f;


    [Header("Player Input")]
    public InputActionAsset InputActions;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;
    private InputAction attackAction;
    private InputAction buildAction;
    private InputAction nextBuildingAction;
    private InputAction prevBuildingAction;


    [Header("Player States")]
    public PlayerState currPlayerState;

    public PlayerGroundedState playerGroundedState;
    public PlayerAirState playerAirState;
    public PlayerDashState playerDashState;
    public PlayerAttackState playerAttackState;
    public PlayerDamagedState playerDamagedState;

    public PlayerIdleState playerIdleState;
    public PlayerRunState playerRunState;
    public PlayerJumpState playerJumpState;
    public PlayerFallState playerFallState;
    public PlayerAttack1State playerAttack1State;
    public PlayerAttack2State playerAttack2State;
    public PlayerAttack3State playerAttack3State;
    

    [Header("Others")]
    public Rigidbody2D rb;
    public Animator animator;

    public float distanceToGround;
    public float normalGravity;
    public float jumpGrvaity;
    public float dashGravity;

    [SerializeField] private bool isHumanInput;
    [SerializeField] private PlayerAgent playerAgent;
    [SerializeField] private EnemyAgent enemyAgent;

    [SerializeField] private LayerMask playerGroundedLayerMask;
    [SerializeField] private BoxCollider2D playerCollider;


    private void OnEnable()
    {
        if (!isHumanInput) { return; } // controlled by ML-Agent

        InputActions.FindActionMap("Player").Enable();

        moveAction = InputSystem.actions.FindAction("Move");
        jumpAction = InputSystem.actions.FindAction("Jump");
        dashAction = InputSystem.actions.FindAction("Dash");
        attackAction = InputSystem.actions.FindAction("Attack");
        buildAction = InputSystem.actions.FindAction("Build");
        nextBuildingAction = InputSystem.actions.FindAction("Next");
        prevBuildingAction = InputSystem.actions.FindAction("Previous");

        jumpAction.started += OnJumpStarted;
        jumpAction.canceled += OnJumpCanceled;

        dashAction.performed += OnDashPerformed;

        attackAction.performed += OnAttackPerformed;

        buildAction.performed += OnBuildPerformed;
        nextBuildingAction.performed += OnNextBuildingPerformed;
        prevBuildingAction.performed += OnPrevBuildingPerformed;
    }

    private void OnDisable()
    {
        if (!isHumanInput) { return; } // controlled by ML-Agent

        jumpAction.started -= OnJumpStarted;
        jumpAction.canceled -= OnJumpCanceled;

        dashAction.performed -= OnDashPerformed;

        attackAction.performed -= OnAttackPerformed;

        buildAction.performed -= OnBuildPerformed;
        nextBuildingAction.performed -= OnNextBuildingPerformed;
        prevBuildingAction.performed -= OnPrevBuildingPerformed;

        InputActions.FindActionMap("Player").Disable();
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        playerIdleState.SetUp();
        playerRunState.SetUp();
        playerJumpState.SetUp();
        playerFallState.SetUp();
        playerAttack1State.SetUp();
        playerAttack2State.SetUp();
        playerAttack3State.SetUp();

        playerGroundedState.SetUp();
        playerAirState.SetUp();
        playerDashState.SetUp();
        playerAttackState.SetUp();
        playerDamagedState.SetUp();

        currPlayerState = playerGroundedState;
    }

    public void SetAnimation(string animName)
    {
        animator.Play(animName);
        Debug.Log("Animation: playing" + animName);
    }

    private void FixedUpdate()
    {
        currPlayerState.FixedUpdateStates();
    }

    void Update()
    {
        if (isHumanInput)
        {
            moveInput = moveAction.ReadValue<Vector2>();
        }
        
        currPlayerState.UpdateStates();

        // Consume and perform the jump
        if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f && !isJumping)
        {
            isJumping = true;
        }

        if (jumpBufferCounter > 0)
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        if (dashCDCounter > 0)
        {
            dashCDCounter -= Time.deltaTime;
        }

        if (dashBufferTimeCounter > 0)
        {
            dashBufferTimeCounter -= Time.deltaTime;

            if (dashCDCounter <= 0 && !isDamaged && !isAttacking)
            {
                isDashing = true;
            }
        }

        if (attackCDCounter > 0)
        {
            attackCDCounter -= Time.deltaTime;
        }

        if (attackBufferCounter > 0)
        {
            attackBufferCounter -= Time.deltaTime;

            if (attackCDCounter <= 0 && !isDamaged)
            {
                StartAttack();
            }
        }

        if (attackComboCDCounter > 0)
        {
            attackComboCDCounter -= Time.deltaTime;
        }
        else
        {
            nextAttack = AttackCombo.FIRST;
        }

        if (invincibleTimeCounter > 0)
        {
            invincibleTimeCounter -= Time.deltaTime;
        }
    }

    public void Move()
    {
        rb.linearVelocity = new Vector2(moveInput.x * moveSpeed, rb.linearVelocity.y);

        if (moveInput.x > 0 && !isFacingRight)
        {
            Flip();
        }
        else if (moveInput.x < 0 && isFacingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        float newDirection = isFacingRight ? 180f : 0f;

        isFacingRight = !isFacingRight;

        Vector3 rotation = new(transform.rotation.x, newDirection, transform.rotation.z);
        transform.rotation = Quaternion.Euler(rotation);
    }

    public bool IsGrounded()
    {
        float extraLength = 0.1f;
        RaycastHit2D raycastHit = Physics2D.BoxCast(playerCollider.bounds.center, playerCollider.bounds.size, 0f, Vector2.down, extraLength, playerGroundedLayerMask);

        // Visualize the ground check
        /*Color rayColor;
        if (raycastHit.collider != null)
        {
            rayColor = Color.green;
        }
        else
        {
            rayColor = Color.red;
        }
        Debug.DrawRay(playerCollider.bounds.center + new Vector3(playerCollider.bounds.extents.x, 0), Vector2.down * (playerCollider.bounds.extents.y + extraLength), rayColor);
        Debug.DrawRay(playerCollider.bounds.center - new Vector3(playerCollider.bounds.extents.x, 0), Vector2.down * (playerCollider.bounds.extents.y + extraLength), rayColor);
        Debug.DrawRay(playerCollider.bounds.center - new Vector3(playerCollider.bounds.extents.x, playerCollider.bounds.extents.y + extraLength), Vector2.right * (playerCollider.bounds.extents.x * 2f), rayColor);

        Debug.Log(raycastHit.collider);*/

        return raycastHit.collider != null;
    }

    private void StartAttack()
    {
        switch (nextAttack)
        {
            case AttackCombo.FIRST:
                attackCDCounter = attackCD1;
                break;

            case AttackCombo.SECOND:
                attackCDCounter = attackCD2;
                break;

            case AttackCombo.THIRD:
                attackCDCounter = attackCD3;
                break;

            default:
                break;
        }
        ;

        attackBufferCounter = 0;
        isAttacking = true;
    }

    public void PerformAttack(float attackTime, int attackDamage, float attackDelay)
    {
        attackHitBox.damage = attackDamage;

        attackingCoroutine = StartCoroutine(HandleAttackHitbox(attackTime, attackDelay));
    }

    private IEnumerator HandleAttackHitbox(float attackTime, float attackDelay)
    {
        yield return new WaitForSeconds(attackDelay);
        attackHitBox.gameObject.SetActive(true);

        CameraShakeManager.Instance.GenerateCameraShake(attackCameraImpulseSource, attackCameraShakeForce);

        yield return new WaitForSeconds(attackTime - attackDelay);
        attackHitBox.gameObject.SetActive(false);

        attackingCoroutine = null;
    }

    private void OnJumpStarted(InputAction.CallbackContext ctx)
    {
        jumpBufferCounter = jumpBufferTime;
        isHoldingJump = true;
    }

    private void OnJumpCanceled(InputAction.CallbackContext ctx)
    {
        isHoldingJump = false;

        // Check distance to ground
        /*RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, Mathf.Infinity, LayerMask.GetMask("Terrain"));

        if (hit.collider != null)
        {
            distanceToGround = hit.distance;
            Debug.Log("Distance to ground: " + distanceToGround);
        }*/
    }

    private void OnDashPerformed(InputAction.CallbackContext ctx)
    {
        dashBufferTimeCounter = dashBufferTime;
    }

    private void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        if (isBuilding)
        {
            BuildingManager.Instance.PerformBuild();
            return;
        }

        attackBufferCounter = attackBufferTime;
    }

    private void OnBuildPerformed(InputAction.CallbackContext ctx)
    {
        if (isAttacking || isDamaged)
        {
            return;
        }

        isBuilding = !isBuilding;
        if (isBuilding)
        {
            Time.timeScale = buildingTimeScale;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;

            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Confined;
        }
        else
        {
            BuildingManager.Instance.ExitBuildMode();
        }
    }

    private void OnNextBuildingPerformed(InputAction.CallbackContext ctx)
    {
        BuildingManager.Instance.CycleBuildings(1);
    }

    private void OnPrevBuildingPerformed(InputAction.CallbackContext ctx)
    {
        BuildingManager.Instance.CycleBuildings(-1);
    }

    public void TakeDamage(int damage, Vector2 damageSourcePos, float force)
    {
        if (isDamaged || invincibleTimeCounter > 0)
        {
            return;
        }

        // ML-Agent
        if (!isHumanInput)
        {
            playerAgent.OnPlayerTakeDamage();
        }

        isDamaged = true;

        if (attackingCoroutine != null)
        {
            StopCoroutine(attackingCoroutine);
            attackingCoroutine = null;
            attackHitBox.gameObject.SetActive(false);

            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        playerHP -= damage;
        if (playerHP <= 0)
        {
            OnDeath();
        }

        // apply knockback force
        Vector2 direction = (rb.position - damageSourcePos).normalized;
        rb.linearVelocity = Vector2.zero;
        rb.AddForce(direction * force, ForceMode2D.Impulse);

        StartCoroutine(CancelKnockbackForce(0.2f));
    }

    private IEnumerator CancelKnockbackForce(float duration)
    {
        yield return new WaitForSeconds(duration);
        rb.linearVelocity = Vector2.zero;
    }

    public void OnDeath()
    {
        if (!isHumanInput)
        {
            playerAgent.OnPlayerDeath();
            //return; // for playerAgent vs BTenemy
        }

        if (enemyAgent != null)
        {
            enemyAgent.OnPlayerDeath();
            return;
        }

        gameObject.SetActive(false);
    }

    /* For ML-Agents */
    public void HandleJumpStarted()
    {
        jumpBufferCounter = jumpBufferTime;
        isHoldingJump = true;
    }

    public void HandleJumpCanceled()
    {
        isHoldingJump = false;
    }

    public void HandleDashPerformed()
    {
        dashBufferTimeCounter = dashBufferTime;
    }

    public void HandleAttackPerformed()
    {
        attackBufferCounter = attackBufferTime;
    }

    public bool HandleBuildPerformed(int x, int y) 
    {
        return BuildingManager.Instance.MLPerformBuild(x, y);
    }

    public void HandleSwitchToBuild()
    {
        if (isAttacking || isDamaged)
        {
            return;
        }

        isBuilding = !isBuilding;
        if (!isBuilding)
        {
            BuildingManager.Instance.ExitBuildMode();
        }
        else
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Confined;
        }
    }

    public void SetMoveInput(Vector2 newMoveInput)
    {
        moveInput = newMoveInput;
    }
}