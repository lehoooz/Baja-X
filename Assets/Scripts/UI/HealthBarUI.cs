using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [Header("Player Health")]
    public Health playerHealth;

    [Header("Segmen HP (kiri ke kanan)")]
    public Image[] segments;

    private void Start()
    {
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged.AddListener(UpdateHealthBar);
            UpdateHealthBar(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        }
    }

    public void UpdateHealthBar(int currentHealth, int maxHealth)
    {
        if (segments == null || segments.Length == 0) return;
        if (maxHealth <= 0) return;

        int visible = Mathf.CeilToInt((float)currentHealth / maxHealth * segments.Length);

        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i] != null)
                segments[i].gameObject.SetActive(i < visible);
        }
    }
}