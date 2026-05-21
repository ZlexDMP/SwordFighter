using Fusion;
using UnityEngine;

/// <summary>
/// プレイヤーの移動、攻撃、HP、オンライン同期を統合管理するメインコントローラー
/// </summary>
public class PlayerController : NetworkBehaviour
{
    [Header("Components")]
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private Transform _cameraContainer;
    [SerializeField] private Animator _firstPersonAnimator;
    [SerializeField] private NetworkMecanimAnimator _thirdPersonAnimator;

    [Header("Movement Settings")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 4f;
    public float crouchSpeed = 2f;
    public float jumpPower = 3f;
    public float acceleration = 20f;
    public float airAcceleration = 5f;
    private float _moveSpeed;

    [Header("Step & Slope Settings")]
    public float stepOffset = 0.5f;
    public float slopeLimit = 45f;
    [SerializeField] private float _stepDistance = 0.5f;
    [SerializeField] private float _slopeDistance = 0.6f;
    private Vector3 _stepRayOffset = new Vector3(0f, 0.05f, 0f);

    [Header("Camera & Input")]
    public float mouseSensitivity = 10f;
    public bool autoSprint = false;
    public bool autoJump = true;
    private float _xRotation;
    private Vector3 _inputDirection;

    [Header("Health System")]
    public int MaxHp = 10;
    [Networked] private int _onlineHp { get; set; }
    private int _offlineHp;

    [Header("Attack Settings")]
    public float chargeThreshold = 0.5f;
    private float _chargeTime = 0f;

    // アニメーターハッシュ（高速化のため）
    private static readonly int ChargeAttackHash = Animator.StringToHash("ChargeAttack");
    private static readonly int Attack1Hash = Animator.StringToHash("Attack1");
    private static readonly int Attack2Hash = Animator.StringToHash("Attack2");
    private static readonly int Attack3Hash = Animator.StringToHash("Attack3");

    // 状態管理
    public enum MovementState { walking, sprinting, crouching }
    public MovementState state;
    private bool _jumpFlag;
    private bool _pushFlag;
    private bool _isGrounded;

    [Networked] public bool IsPlayer1 { get; set; }

    public int playerHp
    {
        get => (Object != null && Object.IsValid) ? _onlineHp : _offlineHp;
        set
        {
            if (Object != null && Object.IsValid) _onlineHp = value;
            else _offlineHp = value;
        }
    }
    void Awake()
    {
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        _offlineHp = MaxHp;
    }

    public override void Spawned()
    {
        if (HasStateAuthority) _onlineHp = MaxHp;

        if (HasInputAuthority)
        {
            IsPlayer1 = Runner.IsServer;
            RegisterToUI();
        }
    }

    void Start()
    {

        // 他人のカメラは無効化
        if (Object != null && !HasInputAuthority)
        {
            if (_cameraContainer != null) _cameraContainer.gameObject.SetActive(false);
            return;
        }

        // オフライン時の初期化
        if (Object == null)
        {
            playerHp = MaxHp;
            RegisterToUI();
        }

        LockCursor(true);

    }

    private void RegisterToUI()
    {
        HealthGauge gui = FindAnyObjectByType<HealthGauge>();
        if (gui != null) gui.Setup(this);
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Update()
    {
        if (Object != null && !HasInputAuthority) return;
        if (playerHp <= 0)
        {
            LockCursor(false);
            return;
        }

        HandleInput();
        HandleCameraRotation();
        AttackHandler();
        StateHandler();
    }

    private void HandleInput()
    {
        _inputDirection = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")).normalized;

        if (Input.GetKey(KeyCode.Space) && _isGrounded)
        {
            if (!_pushFlag)
            {
                _pushFlag = true;
                _jumpFlag = true;
            }
        }
        else
        {
            _pushFlag = false;
        }

        // しゃがみスケーリング
        float targetYScale = Input.GetKey(KeyCode.LeftShift) ? 0.8f : 1.0f;
        transform.localScale = new Vector3(transform.localScale.x, targetYScale, transform.localScale.z);
    }

    private void HandleCameraRotation()
    {
        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity * Time.deltaTime;

        transform.Rotate(Vector3.up * mouseX);
        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -90f, 90f);
        _cameraContainer.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
    }

    void FixedUpdate()
    {
        if (Object == null) ExecutePhysics();
    }

    public override void FixedUpdateNetwork()
    {
        if (HasInputAuthority) ExecutePhysics();
    }

    private void ExecutePhysics()
    {
        Move();
        if (autoJump) HandleStepMovement();

        if (_jumpFlag)
        {
            _rb.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);
            _jumpFlag = false;
        }
    }

    void Move()
    {
        Vector3 moveDir = transform.TransformDirection(_inputDirection);
        Vector3 targetVelocity = moveDir * _moveSpeed;
        Vector3 currentVelocity = _rb.linearVelocity;
        Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0, currentVelocity.z);

        float accel = _isGrounded ? acceleration : airAcceleration;
        Vector3 steeredVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, accel * Time.fixedDeltaTime);

        _rb.linearVelocity = new Vector3(steeredVelocity.x, currentVelocity.y, steeredVelocity.z);
    }

    private void HandleStepMovement()
    {
        if (_inputDirection.z <= 0 || !_isGrounded) return;

        var rayPos = _rb.position + _stepRayOffset;
        if (Physics.Linecast(rayPos, rayPos + transform.forward * _stepDistance, out var hit))
        {
            float angle = Vector3.Angle(transform.up, hit.normal);
            bool isLowStep = !Physics.Linecast(_rb.position + Vector3.up * stepOffset, _rb.position + Vector3.up * stepOffset + transform.forward * _slopeDistance);

            if (angle <= slopeLimit || (angle > slopeLimit && isLowStep))
            {
                Vector3 stepVel = Quaternion.FromToRotation(Vector3.up, hit.normal) * transform.forward * _moveSpeed;
                _rb.linearVelocity = new Vector3(0, stepVel.y, 0) + transform.forward * _moveSpeed;
            }
        }
    }

    public void TakeDamage(int damage, Vector3 attackerPosition)
    {
        if (playerHp <= 0) return;

        playerHp -= damage;
        ApplyKnockback(attackerPosition, 8.5f);

        if (playerHp <= 0)
        {
            if (Object != null && Object.IsValid) RPC_NotifyDead();
            else RoundManager.Instance?.OnPlayerDied(this);
        }
    }

    public void ApplyKnockback(Vector3 sourcePosition, float power)
    {
        Vector3 dir = (transform.position - sourcePosition).normalized;
        dir.y = _isGrounded ? 0.6f : 0.1f;
        _rb.AddForce(dir * power, ForceMode.Impulse);
    }
    private void OnTriggerStay(Collider other) => _isGrounded = true;
    private void OnTriggerExit(Collider other) => _isGrounded = false;

    void StateHandler()
    {
        // しゃがむ
        if ((Input.GetKey(KeyCode.LeftShift)) == true)
        {
            state = MovementState.crouching;
            _moveSpeed = crouchSpeed;
        }
        // 走る
        else if ((Input.GetKey(KeyCode.LeftControl) || autoSprint) == true && _inputDirection.z > 0)
        {
            state = MovementState.sprinting;
            _moveSpeed = sprintSpeed;
        }
        // 歩く
        else
        {
            state = MovementState.walking;
            _moveSpeed = walkSpeed;
        }
    }

    void AttackHandler()
    {
        if (Input.GetMouseButtonDown(0)) _chargeTime = 0f;

        if (Input.GetMouseButton(0))
        {
            _chargeTime += Time.deltaTime;
        }

        if (Input.GetMouseButtonUp(0))
        {
            AnimatorStateInfo info = _firstPersonAnimator.GetCurrentAnimatorStateInfo(0);

            if (_chargeTime >= chargeThreshold)
            {
                _firstPersonAnimator.SetTrigger(ChargeAttackHash);
            }
            else
            {
                if (info.IsName("Attack2")) TriggerAttack(Attack3Hash);
                else if (info.IsName("Attack1")) TriggerAttack(Attack2Hash);
                else if (!info.IsTag("Attack")) TriggerAttack(Attack1Hash);
            }
            _chargeTime = 0f;
        }
    }

    private void TriggerAttack(int hash)
    {
        _firstPersonAnimator.SetTrigger(hash);
        _thirdPersonAnimator.SetTrigger(hash);
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
    public void RPC_NotifyDead() => RoundManager.Instance?.OnPlayerDied(this);
    public void ResetStatus(Vector3 resetPos, Quaternion resetRot)
    {
        playerHp = MaxHp;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
        transform.SetPositionAndRotation(resetPos, resetRot);
        LockCursor(true);
    }
}