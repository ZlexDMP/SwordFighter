using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ゲームの勝敗、ラウンド管理、リセット処理を担当するマネージャー
/// </summary>
public class RoundManager : NetworkBehaviour
{
    public static RoundManager Instance;

    [Header("Win Count (Static)")]
    public static int playerWinCount = 0;
    public static int enemyWinCount = 0;

    [Header("Reset Points")]
    [SerializeField] private Transform _playerSpawnPoint;
    [SerializeField] private Transform _enemySpawnPoint;

    [Header("Actors")]
    public PlayerController player;      // ローカルプレイヤー
    public EnemyAI enemy;               // AI（オフライン時）
    private PlayerController _remotePlayer; // 対戦相手（オンライン時）

    [Header("UI References")]
    [SerializeField] private GameObject _resultPanel;
    [SerializeField] private Text _resultText;
    [SerializeField] private Text _playerWinText;
    [SerializeField] private Text _enemyWinText;

    [Header("Game Rules")]
    public int gameWinCount = 2;
    private bool _roundOver = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject); // 重複防止
    }

    void Start()
    {
        UpdateWinCountUI();
    }

    /// <summary>
    /// プレイヤー生成時に自信を登録する
    /// </summary>
    public void RegisterPlayer(PlayerController pc)
    {
        if (pc.Object == null || pc.HasInputAuthority)
        {
            player = pc;
        }
        else
        {
            _remotePlayer = pc;
        }
    }

    /// <summary>
    /// いずれかのプレイヤーが死亡した際の処理
    /// </summary>
    public void OnPlayerDied(PlayerController deadPlayer)
    {
        if (_roundOver) return;
        _roundOver = true;

        // 操作権を持っている自分が死んだ、あるいはオフラインで自分が死んだ場合
        bool isLocalPlayerDead = deadPlayer.HasInputAuthority || (deadPlayer.Object == null && deadPlayer == player);

        if (isLocalPlayerDead)
        {
            enemyWinCount++;
            Debug.Log("Result: DEFEAT");
        }
        else
        {
            playerWinCount++;
            Debug.Log("Result: VICTORY");
        }

        ProcessRoundEnd();
    }

    /// <summary>
    /// 敵AIが死亡した際の処理（オフライン専用）
    /// </summary>
    public void OnEnemyAIDied(EnemyAI deadEnemy)
    {
        if (_roundOver) return;
        _roundOver = true;

        playerWinCount++;
        Debug.Log("Result: AI Defeated");

        ProcessRoundEnd();
    }

    private void ProcessRoundEnd()
    {
        UpdateWinCountUI();

        if (playerWinCount >= gameWinCount || enemyWinCount >= gameWinCount)
        {
            ShowResult(playerWinCount >= gameWinCount);
        }
        else
        {
            // 文字列ではなく nameof を使うことでリネーム耐性を上げる
            Invoke(nameof(RestartRound), 3.0f);
        }
    }

    private void UpdateWinCountUI()
    {
        if (_playerWinText != null) _playerWinText.text = playerWinCount.ToString();
        if (_enemyWinText != null) _enemyWinText.text = enemyWinCount.ToString();
    }

    private void ShowResult(bool isPlayerWin)
    {
        if (_resultPanel == null) return;

        _resultPanel.SetActive(true);
        _resultText.text = isPlayerWin ? "YOU WIN" : "DEFEAT";
        _resultText.color = isPlayerWin ? Color.yellow : Color.red;

        // カーソルロック解除
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // 静的変数をリセット（タイトルに戻る前にリセットするのが安全）
        playerWinCount = 0;
        enemyWinCount = 0;

        Invoke(nameof(BackToTitle), 5f);
    }

    public async void BackToTitle()
    {
        var runner = FindFirstObjectByType<NetworkRunner>();
        if (runner != null)
        {
            await runner.Shutdown(true, ShutdownReason.Ok);
        }
        SceneManager.LoadScene("TitleScene");
    }

    private void RestartRound()
    {
        _roundOver = false;

        // 全プレイヤーをリセット
        PlayerController[] allPlayers = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

        foreach (var pc in allPlayers)
        {
            // オフラインまたはサーバー(PlayerID 1)の場合はPlayerSpawnPointへ
            // それ以外はEnemySpawnPointへ
            bool isFirstPlayer = pc.Object == null || (pc.Object.InputAuthority.PlayerId <= 1);

            Transform targetPoint = isFirstPlayer ? _playerSpawnPoint : _enemySpawnPoint;
            pc.ResetStatus(targetPoint.position, targetPoint.rotation);
        }

        // AIのリセット
        if (enemy != null)
        {
            enemy.ResetEnemy(_enemySpawnPoint.position, _enemySpawnPoint.rotation);
        }
    }
}