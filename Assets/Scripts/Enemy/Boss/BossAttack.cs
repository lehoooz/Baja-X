using UnityEngine;

public class BossAttack : MonoBehaviour
{
    private Transform player;
    private float slamRadius;
    private int slamDamage;
    private float slamKnockback;
    private float slamKnockbackPopUp;
    private Projectile bossProjectilePrefab;
    private Transform firePoint;

    [Header("Tembakan Api (Lobbed)")]
    [SerializeField] private float shootFlightTime = 1.0f; // waktu tempuh bola api (makin lama = busur makin tinggi, makin pendek = makin datar/cepat)

    public void Setup(float slamRadius, int slamDamage, float slamKnockback, float slamKnockbackPopUp,
                      Projectile bossProjectilePrefab, Transform firePoint)
    {
        this.slamRadius = slamRadius;
        this.slamDamage = slamDamage;
        this.slamKnockback = slamKnockback;
        this.slamKnockbackPopUp = slamKnockbackPopUp;
        this.bossProjectilePrefab = bossProjectilePrefab;
        this.firePoint = firePoint;
    }

    private void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.Player != null)
            player = GameManager.Instance.Player;
    }

    public void DoSlam()
    {
        if (player == null) return;
        float dist = Mathf.Abs(player.position.x - transform.position.x);
        if (dist > slamRadius) return;

        Health hp = player.GetComponent<Health>();
        if (hp != null) hp.TakeDamage(slamDamage);

        PlayerMovement pm = player.GetComponent<PlayerMovement>();
        if (pm != null)
        {
            Vector2 dir = new Vector2(Mathf.Sign(player.position.x - transform.position.x), 0f);
            pm.ApplyKnockback(dir, slamKnockback, slamKnockbackPopUp);
        }
    }

    public void DoShoot()
    {
        if (bossProjectilePrefab == null || firePoint == null || player == null) return;
        Vector3 target = GetPlayerCenter(); // posisi terakhir player, tengah badan
        Projectile p = Instantiate(bossProjectilePrefab, firePoint.position, Quaternion.identity);
        p.LaunchAt(target, shootFlightTime);
    }

    // Tengah badan player (pusat CapsuleCollider). Kalau collider nggak ketemu, pakai perkiraan tinggi dada.
    private Vector3 GetPlayerCenter()
    {
        Collider col = player.GetComponent<Collider>();
        if (col == null) col = player.GetComponentInParent<Collider>();
        if (col != null) return col.bounds.center;
        return player.position + Vector3.up * 1.3f;
    }
}
