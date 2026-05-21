using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Threading.Tasks;

/// <summary>
/// タイトル画面のボタン入力とマッチングUIの状態を管理するクラス
/// </summary>
public class TitleManager : MonoBehaviour
{
    [Header("Network References")]
    [SerializeField] private NetworkLauncher _networkLauncher;

    [Header("UI Panels")]
    [SerializeField] private GameObject _matchingPanel;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Text _statusText;

    private const string SceneNameOffline = "Demo";
    private const string TextMatching = "マッチング中...";
    private const string TextCanceling = "キャンセル中...";

    /// <summary>
    /// オフラインモード開始
    /// </summary>
    public void OnclickOfflineModeButton()
    {
        SceneManager.LoadScene(SceneNameOffline);
    }

    /// <summary>
    /// オンラインモード開始
    /// </summary>
    public void OnclickOnlineModeButton()
    {
        if (_matchingPanel != null && _matchingPanel.activeSelf) return;

        SetMatchingUI(isActive: true, status: TextMatching);

        if (_networkLauncher != null)
        {
            _networkLauncher.StartOnlineMatch();
        }
    }

    /// <summary>
    /// マッチングのキャンセル
    /// </summary>
    public async void OnclickCancelButton()
    {
        if (_networkLauncher == null) return;

        // ボタンの連打防止とテキスト更新
        SetMatchingUI(isActive: true, status: TextCanceling, isButtonInteractable: false);

        try
        {
            // 通信の終了を非同期で待機
            await _networkLauncher.CancelMatch();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TitleManager] キャンセル処理中にエラーが発生しました: {e.Message}");
        }
        finally
        {
            // 成功・失敗に関わらずUIを閉じる
            SetMatchingUI(isActive: false);
        }
    }

    /// <summary>
    /// マッチングUIの状態を一括制御
    /// </summary>
    private void SetMatchingUI(bool isActive, string status = "", bool isButtonInteractable = true)
    {
        if (_matchingPanel != null) _matchingPanel.SetActive(isActive);
        if (_statusText != null) _statusText.text = status;
        if (_cancelButton != null) _cancelButton.interactable = isButtonInteractable;
    }

    /// <summary>
    /// アプリケーションの終了
    /// </summary>
    public void OnclickEndButton()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}