using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 敵の頭上に表示されるHPゲージの演出と位置追従を制御するクラス
/// </summary>
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class EnemyHPGauge : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Image _healthImage;    // 現在のHPバー
    [SerializeField] private Image _burnImage;      // 遅れて減る背景バー

    [Header("Follow Settings")]
    public Transform target;                        // 追従対象（敵の頭上ポイント）

    [Header("Animation Settings")]
    [SerializeField] private float _duration = 0.5f;       // アニメーション時間
    [SerializeField] private float _burnDelay = 0.5f;      // 後追いバーの待機時間

    private float _currentRate = 1f;
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Camera _mainCamera;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        _mainCamera = Camera.main;

        // 初期状態の設定
        _healthImage.fillAmount = 1f;
        _burnImage.fillAmount = 1f;

        // ダメージを受けるまで非表示
        _canvasGroup.alpha = 0;
    }

    /// <summary>
    /// HPゲージの値を更新し、アニメーション演出を再生する
    /// </summary>
    /// <param name="targetRate">目標とするHP割合(0.0~1.0)</param>
    public void SetGauge(float targetRate)
    {
        _currentRate = targetRate;

        // ダメージを受けた瞬間に表示
        _canvasGroup.alpha = 1;

        // 実行中のアニメーションを停止（連続ダメージ時の競合防止）
        _healthImage.DOKill();
        _burnImage.DOKill();

        // メインバーのアニメーション
        _healthImage.DOFillAmount(targetRate, _duration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // メインバー完了後に背景バーを動かす
                _burnImage.DOFillAmount(targetRate, _duration * 0.5f)
                    .SetEase(Ease.InQuad)
                    .SetDelay(_burnDelay);
            });
    }

    private void LateUpdate()
    {
        if (target == null || _mainCamera == null) return;

        UpdatePositionAndVisibility();
    }

    /// <summary>
    /// 3D空間のターゲット位置に合わせてUIの位置と表示・非表示を更新
    /// </summary>
    private void UpdatePositionAndVisibility()
    {
        // ワールド座標をスクリーン座標に変換
        Vector3 screenPos = _mainCamera.WorldToScreenPoint(target.position);

        // カメラの背後、またはダメージを受けていない場合は非表示
        if (screenPos.z < 0 || _currentRate >= 1f)
        {
            _canvasGroup.alpha = 0;
            return;
        }

        // 遮蔽判定（壁の裏なら隠す）
        if (IsOccluded())
        {
            _canvasGroup.alpha = 0;
        }
        else
        {
            _canvasGroup.alpha = 1;
            // Z座標を0にしてUIの座標に反映
            screenPos.z = 0;
            _rectTransform.position = screenPos;
        }
    }

    /// <summary>
    /// カメラとターゲットの間に障害物があるか判定
    /// </summary>
    private bool IsOccluded()
    {
        Vector3 camPos = _mainCamera.transform.position;
        Vector3 direction = target.position - camPos;
        float distance = direction.magnitude;

        // Raycastで障害物を検知
        if (Physics.Raycast(camPos, direction, out RaycastHit hit, distance))
        {
            // ヒットしたものがターゲット自身やその子オブジェクトでなければ「遮蔽されている」
            if (hit.transform != target && !hit.transform.IsChildOf(target.root))
            {
                return true;
            }
        }
        return false;
    }
}