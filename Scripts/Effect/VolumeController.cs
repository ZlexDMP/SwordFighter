using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// AudioMixerの各グループ音量をスライダーで制御し、
/// 設定値をPlayerPrefsに保存・復元するクラス。
/// </summary>
public class VolumeController : MonoBehaviour
{
    [Header("Audio References")]
    [SerializeField] private AudioMixer _mixer;

    [Header("UI References")]
    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private Slider _seSlider;

    // パラメーター名の定数化
    private const string ParamBgm = "BGM";
    private const string ParamSe = "SE";
    private const string KeyBgm = "BGMVolume";
    private const string KeySe = "SEVolume";

    void Start()
    {
        // 1. 保存された値を読み込む（なければ初期値 0.75f）
        float bgmVal = PlayerPrefs.GetFloat(KeyBgm, 0.75f);
        float seVal = PlayerPrefs.GetFloat(KeySe, 0.75f);

        // 2. スライダーの初期値を設定（リスナーが反応してSetBGM/SEが呼ばれる）
        if (_bgmSlider != null) _bgmSlider.value = bgmVal;
        if (_seSlider != null) _seSlider.value = seVal;

        // 3. ミキサーへの即時反映
        SetBGM(bgmVal);
        SetSE(seVal);
    }

    /// <summary>
    /// BGM音量を設定（スライダーのOnValueChangedから呼び出し）
    /// </summary>
    public void SetBGM(float value)
    {
        ApplyVolume(ParamBgm, value);
        PlayerPrefs.SetFloat(KeyBgm, value);
    }

    /// <summary>
    /// SE音量を設定（スライダーのOnValueChangedから呼び出し）
    /// </summary>
    public void SetSE(float value)
    {
        ApplyVolume(ParamSe, value);
        PlayerPrefs.SetFloat(KeySe, value);
    }

    /// <summary>
    /// 線形値(0~1)をデシベル(-80~0)に変換してミキサーに適用する
    /// </summary>
    private void ApplyVolume(string paramName, float linearValue)
    {
        if (_mixer == null) return;

        // 0の時にLog10を計算するとマイナス無限になるため、最小値を-80dBに固定する
        float db = (linearValue > 0) ? Mathf.Log10(linearValue) * 20 : -80f;
        _mixer.SetFloat(paramName, db);
    }

    // アプリが閉じられる、または非表示になる際に保存を確定
    private void OnApplicationPause(bool pause)
    {
        if (pause) PlayerPrefs.Save();
    }
}