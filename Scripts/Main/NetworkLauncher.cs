using Fusion;
using System.Linq;
using UnityEngine;
using System.Threading.Tasks;
using System;

/// <summary>
/// Photon Fusionを使用したオンラインマッチングの開始・キャンセルを管理するクラス
/// </summary>
public class NetworkLauncher : MonoBehaviour
{
    private NetworkRunner _runner;
    private bool _isCancelling = false;

    /// <summary>
    /// オンラインマッチングを開始する
    /// </summary>
    public async void StartOnlineMatch()
    {
        try
        {
            _isCancelling = false;

            // 既存のRunnerがあれば破棄
            if (_runner != null)
            {
                await CancelMatch();
            }

            _runner = gameObject.AddComponent<NetworkRunner>();
            _runner.ProvideInput = true;

            var startGameArgs = new StartGameArgs()
            {
                GameMode = GameMode.Shared,
                PlayerCount = 2,
                SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
            };

            var result = await _runner.StartGame(startGameArgs);

            if (result.Ok)
            {
                Debug.Log("<color=cyan>【Network】マッチング待機中...</color>");
                await CheckForPlayersAsync();
            }
            else
            {
                Debug.LogError($"【Network】マッチング開始失敗: {result.ShutdownReason}");
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    /// <summary>
    /// 規定人数が揃うまで待機し、揃い次第シーンを遷移させる
    /// </summary>
    private async Task CheckForPlayersAsync()
    {
        // ループ条件を整理。Runnerの状態とキャンセルフラグを毎ステップ確認
        while (ShouldWait())
        {
            await Task.Delay(100);
        }

        // キャンセルまたはRunner停止時は即座に終了
        if (_isCancelling || _runner == null || !_runner.IsRunning)
        {
            return;
        }

        Debug.Log("<color=green>【Network】2人揃ったのでシーンを切り替えます</color>");
        await _runner.LoadScene("OnlineModeScene");
    }

    /// <summary>
    /// 待機を継続すべきか判定する
    /// </summary>
    private bool ShouldWait()
    {
        return _runner != null &&
               _runner.IsRunning &&
               !_isCancelling &&
               _runner.ActivePlayers.Count() < 2;
    }

    /// <summary>
    /// 進行中のマッチングを安全に停止・破棄する
    /// </summary>
    public async Task CancelMatch()
    {
        if (_runner == null) return;

        _isCancelling = true;
        Debug.Log("<color=yellow>【Network】マッチングをキャンセルしています...</color>");

        // Fusionのシャットダウン処理（false: 自動的なシーン遷移を行わない）
        if (_runner.IsRunning)
        {
            await _runner.Shutdown(false);
        }

        // Runnerコンポーネントのクリーンアップ
        if (_runner != null)
        {
            // SceneManagerも同時に破棄されるよう配慮
            var sceneManager = _runner.GetComponent<NetworkSceneManagerDefault>();
            if (sceneManager != null) Destroy(sceneManager);

            Destroy(_runner);
            _runner = null;
        }

        Debug.Log("<color=yellow>【Network】マッチングを安全にキャンセルしました。</color>");
    }
}