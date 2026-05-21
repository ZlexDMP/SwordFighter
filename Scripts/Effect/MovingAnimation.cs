using UnityEngine;
using UnityEngine.Animations.Rigging;

/// <summary>
/// アニメーションの状態に応じてIKのウェイトを動的に制御し、
/// モーションに「しなり」や「スナップ」を加えるクラス。
/// </summary>
public class MovingAnimation : MonoBehaviour
{
    [Header("Rigging Components")]
    [SerializeField] private Animator _animator;
    [SerializeField] private Rig _rig;
    [SerializeField] private TwoBoneIKConstraint _armIK;

    [Header("IK Weight Settings")]
    [SerializeField] private float _lerpSpeed = 10f; // 変化の滑らかさ

    [Space(10)]
    [SerializeField] private float _defaultWeight = 1.0f;
    [SerializeField] private float _defaultRotWeight = 1.0f;

    [Space(5)]
    [SerializeField] private float _attackWeight = 0.8f;    // 攻撃時の腕の固定強度
    [SerializeField] private float _attackRotWeight = 0.1f; // 攻撃時の手首の自由度

    // アニメータータグのハッシュ化（高速化）
    private static readonly int AttackTagHash = Animator.StringToHash("Attack");

    void Awake()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (_animator == null || _rig == null || _armIK == null) return;

        UpdateIKWeights();
    }

    private void UpdateIKWeights()
    {
        // 1. 現在および次の遷移先のステート情報を取得
        AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo nextState = _animator.GetNextAnimatorStateInfo(0);

        // 2. 「Attack」タグがついているか判定
        bool isAttacking = state.tagHash == AttackTagHash || nextState.tagHash == AttackTagHash;

        // 3. 目標となるウェイトを決定
        float targetWeight = _defaultWeight;
        float targetRotWeight = _defaultRotWeight;

        if (isAttacking)
        {
            targetWeight = _attackWeight;    // 攻撃時は少しIKを緩めて「しなり」を出す
            targetRotWeight = _attackRotWeight; // 手首をアニメーション本来の動きに任せてスナップを活かす
        }

        // 4. 滑らかにウェイトを適用（カクつきを防止）
        float t = Time.deltaTime * _lerpSpeed;

        _rig.weight = Mathf.Lerp(_rig.weight, targetWeight, t);

        // IKデータ内のRotationWeightを更新
        var data = _armIK.data;
        data.targetRotationWeight = Mathf.Lerp(data.targetRotationWeight, targetRotWeight, t);
        _armIK.data = data; // 構造体の場合は再代入が必要
    }
}
