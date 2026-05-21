using UnityEngine;
using System.Collections;

/// <summary>
/// 攻撃ヒット時のヒットストップ演出とエフェクト生成を管理するクラス
/// </summary>
public class HitEffectManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private GameObject _hitEffectPrefab;

    [Header("Hit Stop Settings")]
    [SerializeField] private float _stopDuration = 0.2f;    // 止まる時間（秒）
    [SerializeField, Range(0f, 1f)] private float _animSpeedDuringStop = 0.1f; // 停止中の速度

    [Header("Effect Settings")]
    [SerializeField] private float _effectDestroyTime = 1.5f;

    private Coroutine _hitStopCoroutine;

    void Awake()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
    }

    /// <summary>
    /// ヒットストップ演出を開始する
    /// </summary>
    public void HitStop()
    {
        // すでに実行中のヒットストップがあれば停止して上書き
        if (_hitStopCoroutine != null)
        {
            StopCoroutine(_hitStopCoroutine);
        }

        _hitStopCoroutine = StartCoroutine(DoHitStop());
    }

    private IEnumerator DoHitStop()
    {
        if (_animator == null) yield break;

        _animator.speed = _animSpeedDuringStop;

        // 指定した秒数だけ待機（Time.timeScaleの影響を受けるWaitForSecondsを使用）
        yield return new WaitForSeconds(_stopDuration);

        _animator.speed = 1f;
        _hitStopCoroutine = null;
    }

    /// <summary>
    /// 指定座標にヒットエフェクトを生成する
    /// </summary>
    public void PlayHitEffect(Vector3 position)
    {
        if (_hitEffectPrefab == null) return;

        GameObject effect = Instantiate(_hitEffectPrefab, position, Quaternion.identity);
        Destroy(effect, _effectDestroyTime);
    }
}
