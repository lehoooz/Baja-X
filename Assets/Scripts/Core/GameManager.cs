using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mengatur alur game: game over saat pemain mati (DeathCanvas), stage clear saat boss mati (scene baru, nanti).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Respawn")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform initialSpawnPoint; // boleh kosong, pakai posisi awal pemain

    [Header("UI")]
    [SerializeField] private DeathCanvasManager deathCanvasManager;

    [Header("Win / Lose")]
    [SerializeField] private float winDelay = 1.5f;  // jeda sebelum pindah ke scene win (nanti)
    [SerializeField] private float loseDelay = 1f;   // jeda sebelum DeathCanvas muncul

    [Header("Efek Mati")]
    [SerializeField] private GameObject playerDeathEffect;

    public Transform Player => player;

    private Vector3 respawnPoint;
    private Health playerHealth;
    private bool isGameEnded; // true kalau sudah menang/kalah, supaya panel tidak dobel

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        respawnPoint = initialSpawnPoint != null ? initialSpawnPoint.position : player.position;
        playerHealth = player.GetComponent<Health>();
        playerHealth.OnDeath.AddListener(GameOver);
        playerHealth.OnDamaged.AddListener((damage) => AudioManager.Instance?.PlayHurt());
    }

    private void Start()
    {
        // Mainkan BGM stage hanya di Level1 (di LevelBos, BGM boss dimainkan saat boss aktif).
        if (SceneManager.GetActiveScene().name == "Level1")
        {
            AudioManager.Instance?.PlayStageMusic();
        }
    }

    public void SetRespawnPoint(Vector3 point)
    {
        respawnPoint = point;
    }

    private void GameOver()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        // Ledakan biru di posisi pemain sebelum dia hilang.
        if (player != null && playerDeathEffect != null)
        {
            Vector3 spawnPos = player.position + Vector3.up * 1.3f;
            Collider col = player.GetComponent<Collider>();
            if (col != null)
                spawnPos = col.bounds.center;
            GameObject fx = Instantiate(playerDeathEffect, spawnPos, Quaternion.identity);
            Destroy(fx, 2f);
        }
        // Pemain langsung hilang begitu mati — tidak melayang, tidak ada animasi.
        // Aman karena tombol restart me-reload scene dan player dibuat ulang.
        if (player != null) Destroy(player.gameObject);
        StartCoroutine(ShowGameOverAfterDelay());
    }

    private System.Collections.IEnumerator ShowGameOverAfterDelay()
    {
        yield return new WaitForSeconds(loseDelay);
        if (deathCanvasManager != null) deathCanvasManager.Show();
        else Debug.LogError("[GameManager] DeathCanvasManager belum di-drag di Inspector GameManager!");
    }

    public void StageClear()
    {
        if (isGameEnded) return;
        isGameEnded = true;
        StartCoroutine(ShowWinAfterDelay());
    }

    private System.Collections.IEnumerator ShowWinAfterDelay()
    {
        yield return new WaitForSeconds(winDelay);
        LoadingScreenManager.LoadScene("CutsceneEnding");
    }
}