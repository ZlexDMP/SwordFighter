using UnityEngine;

/// <summary>
/// 武器の空振り音や命中音などのサウンドエフェクトを制御するクラス
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class WeaponSoundHandler : MonoBehaviour
{
    [Header("Audio Clips")]
    [SerializeField] private AudioClip _swingClip;
    [SerializeField] private AudioClip _hitClip;

    [Header("Settings")]
    [Range(0f, 2f)][SerializeField] private float _pitchRandomRange = 0.1f;

    private AudioSource _audioSource;
    private float _defaultPitch;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _defaultPitch = _audioSource.pitch;
    }

    /// <summary>
    /// 武器を振った時の音を再生
    /// </summary>
    public void Swing()
    {
        PlaySound(_swingClip);
    }

    /// <summary>
    /// 敵やオブジェクトに当たった時の音を再生
    /// </summary>
    public void Hit()
    {
        PlaySound(_hitClip);
    }

    /// <summary>
    /// 指定されたクリップをランダムなピッチで再生する
    /// </summary>
    private void PlaySound(AudioClip clip)
    {
        if (clip == null || _audioSource == null) return;

        // 音にバリエーションを出すためにピッチをわずかに変化させる
        _audioSource.pitch = _defaultPitch + Random.Range(-_pitchRandomRange, _pitchRandomRange);

        // PlayOneShotを使うことで、音が重なっても途切れずに再生される
        _audioSource.PlayOneShot(clip);
    }
}
