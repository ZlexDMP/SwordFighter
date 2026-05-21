using Fusion;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 武器（剣）の当たり判定とダメージ通知を管理するクラス
/// </summary>
public class SwordAttack : NetworkBehaviour
{
    [Header("Settings")]
    [SerializeField] private int _damage = 1;
    [SerializeField] private Collider _swordCollider;

    [Header("References")]
    public HitEffectManager hiteffect;
    public WeaponSoundHandler se;

    // 多重ヒット防止
    private HashSet<Collider> _hitTargets = new HashSet<Collider>();


    private void Awake()
    {
        // public（またはSerializeField）でセットした剣のコライダーがあれば、それをオフにする
        if (_swordCollider != null)
        {
            _swordCollider.enabled = false;
        }
        else
        {
            Debug.LogError($"{gameObject.name}: 剣のコライダーがセットされていません！");
        }
    }

    /// <summary>
    /// アニメーションイベント等から呼び出し：攻撃判定の開始
    /// </summary>
    public void AttackStart()
    {
        // 操作権がない（他人の画面の）剣なら判定を行わない
        if (Object != null && !HasInputAuthority) return;

        _hitTargets.Clear();
        if (_swordCollider != null) _swordCollider.enabled = true;

        Debug.Log($"[SwordAttack] 攻撃判定開始 (ID: {GetInstanceID()})");
    }

    /// <summary>
    /// アニメーションイベント等から呼び出し：攻撃判定の終了
    /// </summary>
    public void AttackEnd()
    {
        if (Object != null && !HasInputAuthority) return;

        if (_swordCollider != null) _swordCollider.enabled = false;
        Debug.Log("[SwordAttack] 攻撃判定終了");
    }

    void OnTriggerEnter(Collider other)
    {
        // 1. 権限・タグ・多重ヒットのチェック
        if (Object != null && !HasInputAuthority) return;
        if (other.CompareTag("Untagged")) return;
        if (_hitTargets.Contains(other)) return;

        // 2. ヒット座標の計算（演出用）
        Vector3 hitPoint = other.ClosestPoint(transform.position);
        if (hitPoint == Vector3.zero) hitPoint = other.bounds.center;

        // 3. 対象に応じたダメージ処理
        if (other.CompareTag("Enemy"))
        {
            HandleEnemyHit(other, hitPoint);
        }
        else if (other.CompareTag("Player"))
        {
            HandlePlayerHit(other, hitPoint);
        }
    }

    private void HandlePlayerHit(Collider other, Vector3 hitPoint)
    {
        if (other.TryGetComponent<PlayerController>(out var targetPC))
        {
            _hitTargets.Add(other);

            if (Object != null)
            {
                // オンライン：RPCで通知
                RPC_TakeDamage(targetPC, _damage, transform.position);
            }
            else
            {
                // オフライン：直接ダメージ
                targetPC.TakeDamage(_damage, transform.position);
            }

            PlayHitEffects(hitPoint, other);
            Debug.Log($"Playerに {_damage} ダメージ");
        }
    }

    private void HandleEnemyHit(Collider other, Vector3 hitPoint)
    {
        if (other.TryGetComponent<EnemyAI>(out var enemy))
        {
            _hitTargets.Add(other);
            enemy.TakeDamage(_damage, transform.position);
            PlayHitEffects(hitPoint, other);
            Debug.Log($"Enemyに {_damage} ダメージ");
        }
    }

    void PlayHitEffects(Vector3 hitPoint, Collider other)
    {
        if (other.TryGetComponent<HitEffectManager>(out var targetEffect))
            targetEffect.PlayHitEffect(hitPoint);

        if (hiteffect != null) hiteffect.HitStop();
        if (se != null) se.Hit();
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
    public void RPC_TakeDamage(PlayerController targetPlayer, int damageAmount, Vector3 attackerPos)
    {
        // StateAuthority（そのプレイヤーを管理している本体）だけがダメージを確定させる
        if (targetPlayer.Object.HasStateAuthority)
        {
            targetPlayer.TakeDamage(damageAmount, attackerPos);
        }
    }
}