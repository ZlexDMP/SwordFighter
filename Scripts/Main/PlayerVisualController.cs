using Fusion;
using UnityEngine;

/// <summary>
/// プレイヤーの視点（一人称/三人称）に応じて、表示するメッシュを切り替えるクラス。
/// 自分の画面では「腕（一人称用）」のみを表示し、他人の画面では「全身（三人称用）」のみを表示する。
/// </summary>
public class PlayerVisualController : NetworkBehaviour
{
    [Header("Visual Meshes")]
    [Tooltip("自分自身の画面で表示する腕のメッシュ")]
    [SerializeField] private GameObject _armsMesh;

    [Tooltip("他人の画面で表示する全身のメッシュ")]
    [SerializeField] private GameObject _bodyMesh;

    public override void Spawned()
    {
        // 割り当てチェック
        if (_armsMesh == null || _bodyMesh == null)
        {
            Debug.LogWarning($"【Visual】{gameObject.name} のメッシュ割り当てが不足しています。");
            return;
        }

        UpdateVisuals();
    }

    /// <summary>
    /// 操作権の有無に基づいてメッシュの有効/無効を切り替える
    /// </summary>
    private void UpdateVisuals()
    {
        if (HasInputAuthority)
        {
            // 【自分自身の場合】
            // 一人称用の腕を表示し、全身メッシュは非表示にする。
            // ※全身メッシュはカメラのCulling Mask（レイヤー設定）で非表示にする手法も併用可能。
            _armsMesh.SetActive(true);
            _bodyMesh.SetActive(false);
        }
        else
        {
            // 【他人の場合】
            // 一人称用の腕は不要なので隠し、キャラクターの全身を表示する。
            _armsMesh.SetActive(false);
            _bodyMesh.SetActive(true);
        }
    }
}