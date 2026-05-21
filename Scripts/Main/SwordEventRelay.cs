using UnityEngine;

/// <summary>
/// アニメーションイベントとSwordAttackスクリプトを中継するクラス。
/// Animatorと同じGameObject、またはその階層に配置して使用する。
/// </summary>
public class SwordEventRelay : MonoBehaviour
{
    [Header("Target Sword Script")]
    [SerializeField] private SwordAttack _sword;

    private void Reset()
    {
        // インスペクターでセットし忘れた時、自動で子オブジェクトから探す（開発補助）
        if (_sword == null)
        {
            _sword = GetComponentInChildren<SwordAttack>();
        }
    }

    /// <summary>
    /// Animation Event: 攻撃判定の開始タイミングで呼び出し
    /// </summary>
    public void RelayAttackStart()
    {
        if (_sword != null)
        {
            _sword.AttackStart();
        }
        else
        {
            Debug.LogWarning($"{gameObject.name}: SwordAttack がアサインされていないため、攻撃を開始できません。");
        }
    }

    /// <summary>
    /// Animation Event: 攻撃判定の終了タイミングで呼び出し
    /// </summary>
    public void RelayAttackEnd()
    {
        if (_sword != null)
        {
            _sword.AttackEnd();
        }
    }
}