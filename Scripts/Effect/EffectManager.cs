using UnityEngine;
using UnityEngine.VFX;

/// <summary>
/// 攻撃時の斬撃エフェクト(VFX Graph)を一括管理するクラス
/// </summary>
public class EffectManager : MonoBehaviour
{
    [Header("Slash Effects")]
    [Tooltip("攻撃1, 2, 3の順番でVFXをセットしてください")]
    [SerializeField] private VisualEffect[] _slashEffects;

    // VFX Graphのイベント名を定数化
    private static readonly string OnPlayEvent = "OnPlay";

    /// <summary>
    /// 指定したインデックスの斬撃エフェクトを再生する
    /// </summary>
    /// <param name="index">エフェクトの番号 (0～)</param>
    public void PlaySlash(int index)
    {
        if (_slashEffects == null || index < 0 || index >= _slashEffects.Length)
        {
            Debug.LogWarning($"{gameObject.name}: インデックス {index} のエフェクトが設定されていません。");
            return;
        }

        if (_slashEffects[index] != null)
        {
            _slashEffects[index].SendEvent(OnPlayEvent);
        }
    }

    public void PlaySlash_01() => PlaySlash(0);
    public void PlaySlash_02() => PlaySlash(1);
    public void PlaySlash_03() => PlaySlash(2);

    private void Reset()
    {
        // 子オブジェクトからVisualEffectを自動で見つけて配列に入れる
        if (_slashEffects == null || _slashEffects.Length == 0)
        {
            _slashEffects = GetComponentsInChildren<VisualEffect>();
        }
    }
}
