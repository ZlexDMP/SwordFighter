using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Unity.Behavior;

/// <summary>
/// 敵キャラクターのAIとステータスを制御するクラス
/// BehaviorGraphと連携し、HP管理、ノックバック、移動制御を行う
/// </summary>
/// [RequireComponent(typeof(Rigidbody), typeof(NavMeshAgent), typeof(BehaviorGraphAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject _hpBarPrefab;        // HPバーのプレハブ
    [SerializeField] private Transform _hpBarSpawnPoint;    // 敵の頭上の位置

    [Header("Player Settings")]
    [SerializeField] private Transform _player;

    // コンポーネント保持用
    private Rigidbody _rb;
    private NavMeshAgent _navAgent;
    private Animator _anim;
    private BehaviorGraphAgent _behaviorAgent;
    private EnemyHPGauge _hpGauge;

    // ステータス関連
    [Header("Status")]
    [SerializeField] private float _maxEnemyHp = 5f;
    private float _currentHp;
    private float _lastHp; // HPの変化検知用

    /// <summary>現在のHP（読み取り専用）</summary>
    public float CurrentHp => _currentHp;

    private void Awake()
    {
        // コンポーネントのキャッシュ
        _rb = GetComponent<Rigidbody>();
        _navAgent = GetComponent<NavMeshAgent>();
        _anim = GetComponent<Animator>();
        _behaviorAgent = GetComponent<BehaviorGraphAgent>();
    }

    void Start()
    {
        InitializeStatus();
        InitializeHpBar();
    }

    void Update()
    {
        UpdateHpGauge();
        UpdateBehaviorParameters();
    }

    /// <summary>
    /// ステータスの初期化
    /// </summary>
    private void InitializeStatus()
    {
        _currentHp = _maxEnemyHp;
        _lastHp = _currentHp;
    }

    /// <summary>
    /// HPバーの生成と初期設定
    /// </summary>
    private void InitializeHpBar()
    {
        if (_hpBarPrefab == null) return;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            GameObject barGo = Instantiate(_hpBarPrefab, canvas.transform);
            _hpGauge = barGo.GetComponent<EnemyHPGauge>();

            // 追従先の設定（指定がなければ自身のtransform）
            if (_hpGauge != null)
            {
                _hpGauge.target = _hpBarSpawnPoint != null ? _hpBarSpawnPoint : transform;
            }
        }
    }

    /// <summary>
    /// HPが変化した時のみゲージを更新
    /// </summary>
    private void UpdateHpGauge()
    {
        if (_currentHp != _lastHp)
        {
            float rate = _currentHp / _maxEnemyHp;
            if (_hpGauge != null) _hpGauge.SetGauge(rate);
            _lastHp = _currentHp;
        }
    }

    /// <summary>
    /// BehaviorGraph（Behavior Tree）に現在の状態を送信
    /// </summary>
    private void UpdateBehaviorParameters()
    {
        if (_behaviorAgent != null)
        {
            _behaviorAgent.SetVariableValue("SelfHP", _currentHp);
        }
        else
        {
            Debug.LogError($"[{gameObject.name}] BehaviorGraphAgentが見つかりません！");
        }
    }

    /// <summary>
    /// ダメージを受ける処理
    /// </summary>
    /// <param name="damage">ダメージ量</param>
    /// <param name="attackerPosition">攻撃者の位置（ノックバック計算用）</param>
    public void TakeDamage(int damage, Vector3 attackerPosition)
    {
        if (_currentHp <= 0) return;

        _currentHp -= damage;
        ApplyKnockback(attackerPosition, 6f);

        if (_currentHp > 0)
        {
            // 被ダメージ時の演出
            _anim.Play("Stun", 0, 0f);
            _behaviorAgent.SetVariableValue("IsStuned", true);
        }
        else
        {
            // 死亡処理
            HandleDeath();
        }
    }

    private void HandleDeath()
    {
        if (RoundManager.Instance != null)
        {
            RoundManager.Instance.OnEnemyAIDied(this);
        }
        _anim.SetTrigger("Death");
    }

    /// <summary>
    /// ノックバックを適用し、一時的にNavMeshAgentを停止させる
    /// </summary>
    public void ApplyKnockback(Vector3 sourcePosition, float power)
    {
        _navAgent.enabled = false;

        Vector3 dir = (transform.position - sourcePosition).normalized;
        dir.y = 0.7f; // 斜め上に浮かせる

        _rb.AddForce(dir * power, ForceMode.Impulse);
        StartCoroutine(ResumeAgentRoutine());
    }

    /// <summary>
    /// 吹っ飛び状態から回復し、NavMeshを再開するコルーチン
    /// </summary>
    private IEnumerator ResumeAgentRoutine()
    {
        yield return new WaitForSeconds(0.5f);

        // 物理的な動きが収まるまで待機
        while (_rb.linearVelocity.magnitude > 0.1f)
        {
            yield return null;
        }

        _navAgent.enabled = true;

        if (_navAgent.isOnNavMesh)
        {
            _navAgent.Warp(transform.position);
            _navAgent.isStopped = false;
        }
    }

    /// <summary>
    /// 自身の向きに基づいた相対移動（BehaviorGraphのアクションから呼ばれる想定）
    /// </summary>
    public void MoveRelative(Vector3 direction, float speed)
    {
        if (_navAgent == null || !_navAgent.enabled) return;

        // ターゲット（プレイヤー）の方を向く処理
        if (_player != null)
        {
            UpdateRotationTowardPlayer();
        }

        // 相対的な移動計算
        Vector3 moveVec = transform.TransformDirection(direction) * speed * Time.deltaTime;
        _navAgent.Move(moveVec);

        // BlendTree用のアニメーションパラメータ更新
        _anim.SetFloat("Horizontal", direction.x);
        _anim.SetFloat("Vertical", direction.z);
    }

    private void UpdateRotationTowardPlayer()
    {
        Vector3 lookTarget = _player.position;
        lookTarget.y = transform.position.y; // 高さを固定
        Vector3 targetDir = lookTarget - transform.position;

        if (targetDir != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(targetDir);
            float rotationStep = _navAgent.angularSpeed * 0.05f;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime * rotationStep
            );
        }
    }

    /// <summary>
    /// ステータスと位置をリセットする（リスポーン等で使用）
    /// </summary>
    public void ResetEnemy(Vector3 resetPos, Quaternion resetRot)
    {
        _currentHp = _maxEnemyHp;
        _lastHp = _currentHp;

        if (_hpGauge != null) _hpGauge.SetGauge(1.0f);

        if (_behaviorAgent != null)
        {
            _behaviorAgent.SetVariableValue("IsStuned", false);
            _behaviorAgent.SetVariableValue("SelfHP", _currentHp);
            _behaviorAgent.Restart();
        }

        _navAgent.enabled = false;
        _navAgent.Warp(resetPos);
        transform.SetPositionAndRotation(resetPos, resetRot);

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        _navAgent.enabled = true;

        if (_anim != null)
        {
            _anim.Play("Idle", 0, 0f);
            _anim.SetFloat("Horizontal", 0);
            _anim.SetFloat("Vertical", 0);
            _anim.Rebind();
        }
    }
}