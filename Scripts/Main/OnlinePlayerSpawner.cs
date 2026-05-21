using Fusion;
using UnityEngine;
using System.Threading.Tasks;

/// <summary>
/// オンラインシーン遷移時にプレイヤーを適切な初期位置へ生成するクラス
/// </summary>
public class OnlinePlayerSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private Transform _spawnPoint1;
    [SerializeField] private Transform _spawnPoint2;

    private async void Start()
    {
        await InitializeAndSpawnAsync();
    }

    /// <summary>
    /// NetworkRunnerの状態を確認し、準備ができ次第プレイヤーを生成する
    /// </summary>
    private async Task InitializeAndSpawnAsync()
    {
        NetworkRunner runner = FindFirstObjectByType<NetworkRunner>();

        // Runnerが有効になり、通信準備（CloudReady）が整うまで待機
        while (runner == null || !runner.IsCloudReady)
        {
            // Runnerが破棄された場合は中断
            if (this == null) return;

            await Task.Yield();

            if (runner == null)
            {
                runner = FindFirstObjectByType<NetworkRunner>();
            }
        }

        await SpawnPlayerAsync(runner);
    }

    /// <summary>
    /// プレイヤーのIDに基づいてスポーン位置を決定し、生成を実行する
    /// </summary>
    /// <param name="runner">現在のNetworkRunner</param>
    private async Task SpawnPlayerAsync(NetworkRunner runner)
    {
        if (runner == null || _playerPrefab == null)
        {
            Debug.LogError("【Spawner】RunnerまたはPrefabが設定されていません。");
            return;
        }

        // プレイヤーIDが偶数なら1番、奇数なら2番のスポーンポイントを選択
        // (Shared Mode等で2人対戦を想定したロジック)
        bool isEvenId = runner.LocalPlayer.PlayerId % 2 == 0;
        Transform targetPoint = isEvenId ? _spawnPoint1 : _spawnPoint2;

        Debug.Log($"<color=cyan>【Spawner】プレイヤーを生成します。PlayerID: {runner.LocalPlayer.PlayerId}</color>");

        try
        {
            // 指定した位置・回転でプレイヤーを非同期生成
            await runner.SpawnAsync(
                _playerPrefab,
                targetPoint.position,
                targetPoint.rotation,
                runner.LocalPlayer
            );
        }
        catch (System.Exception e)
        {
            Debug.LogError($"【Spawner】生成中にエラーが発生しました: {e.Message}");
        }
    }
}