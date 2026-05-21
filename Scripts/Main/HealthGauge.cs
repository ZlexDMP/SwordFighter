using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// プレイヤーのHPを表示するUIクラス。
/// 自身の操作権を持つプレイヤーを自動検出し、ダメージ演出を制御する。
/// </summary>
public class HealthGauge : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Image _healthImage;
    [SerializeField] private Image _burnImage;

    [Header("Animation Settings")]
    [SerializeField] private float _duration = 0.5f;
    [SerializeField] private float _shakeStrength = 20f;
    [SerializeField] private int _shakeVibrato = 100;

    private PlayerController _playerController;
    private int _maxHp;
    private float _currentRate = 1f;
    private Vector3 _originalPos;

    private void Awake()
    {
        _originalPos = transform.localPosition;
    }

    private void Start()
    {
        _originalPos = transform.localPosition;
        SetGauge(1.0f);
    }

    /// <summary>
    /// 指定されたプレイヤー情報を元にゲージを初期化
    /// </summary>
    public void Setup(PlayerController target)
    {
        if (target == null) return;

        _playerController = target;
        _maxHp = target.MaxHp;
        _currentRate = (float)target.playerHp / _maxHp;
    }

    /// <summary>
    /// ゲージの数値を更新し、アニメーションを再生する
    /// </summary>
    /// <param name="targetRate">目標の割合</param>
    /// <param name="playEffect">演出（シェイク等）を再生するか</param>
    public void SetGauge(float targetRate, bool playEffect = true)
    {
        // 既存のアニメーションをクリア
        transform.DOKill(true);
        _healthImage.DOKill();
        _burnImage.DOKill();

        // メインバーのアニメーション
        _healthImage.DOFillAmount(targetRate, _duration);

        // 後追いバーのアニメーション
        _burnImage.DOFillAmount(targetRate, _duration * 0.5f)
            .SetDelay(_duration);

        if (playEffect)
        {
            // シェイク演出。完了後に必ず元の位置に戻るように設定
            transform.DOShakePosition(_duration * 0.5f, _shakeStrength, _shakeVibrato)
                     .OnComplete(() => transform.localPosition = _originalPos);
        }

        _currentRate = targetRate;
    }

    private void Update()
    {
        // 紐付け対象がいない場合は探しに行く
        if (_playerController == null)
        {
            FindMyPlayer();
            return;
        }

        // プレイヤーのHPに変化があった場合のみゲージを更新
        UpdateGaugeWithPlayerHp();
    }

    private void UpdateGaugeWithPlayerHp()
    {
        float targetRate = (float)_playerController.playerHp / _maxHp;

        // 微小な差による更新を防ぐため近似値チェックではなく不一致で判定
        if (!Mathf.Approximately(targetRate, _currentRate))
        {
            SetGauge(targetRate);
        }
    }

    /// <summary>
    /// 操作権(HasInputAuthority)を持つプレイヤーをシーン内から検索して紐付ける
    /// </summary>
    private void FindMyPlayer()
    {
        // FindObjectsByTypeは負荷が高いため注意が必要だが、
        // 初期化時のみ（playerControllerがnullの時のみ）実行されるため許容範囲
        var players = Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

        foreach (var p in players)
        {
            if (p.HasInputAuthority)
            {
                Setup(p);
                Debug.Log($"<color=green>【UI】{p.gameObject.name} との紐付けに成功しました！</color>");
                break;
            }
        }
    }
}
