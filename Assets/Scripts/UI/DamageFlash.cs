using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flash merah full-screen pas player kena damage.
/// Cara pasang: buat Image full-screen di HUDCanvas (warna merah, alpha 0),
/// pasang script ini di Image itu. Otomatis nyambung ke Health player.
/// </summary>
public class DamageFlash : MonoBehaviour
{
    [Header("Flash")]
    [SerializeField] private Image flashImage;
    [SerializeField] private float flashAlpha = 0.35f; // seberapa merah (0-1)
    [SerializeField] private float fadeTime = 0.4f;    // lama pudar (detik)

    [Header("Player (kosongin aja, auto-cari)")]
    [SerializeField] private Health playerHealth;

    private float alpha;

    private void Awake()
    {
        if (flashImage == null)
            flashImage = GetComponent<Image>();

        if (playerHealth == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
                playerHealth = player.GetComponent<Health>();
        }

        if (playerHealth != null)
            playerHealth.OnDamaged.AddListener(OnPlayerDamaged);

        SetAlpha(0f);
    }

    private void OnPlayerDamaged(int damage)
    {
        Flash();
    }

    public void Flash()
    {
        alpha = flashAlpha;
        SetAlpha(alpha);
    }

    private void Update()
    {
        if (alpha <= 0f) return;
        alpha -= flashAlpha * (Time.unscaledDeltaTime / fadeTime);
        if (alpha < 0f) alpha = 0f;
        SetAlpha(alpha);
    }

    private void SetAlpha(float a)
    {
        if (flashImage == null) return;
        Color c = flashImage.color;
        c.a = a;
        flashImage.color = c;
    }
}