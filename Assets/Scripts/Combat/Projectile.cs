using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 30f;
    [SerializeField] private float lifetime = 2f;
    [SerializeField] private int damage = 1; // damage per kena
    [SerializeField] private LayerMask hitLayers; // layer yang membuat peluru hancur

    [Header("Knockback ke Player")]
    [SerializeField] private float playerKnockbackForce = 8f;
    [SerializeField] private float playerKnockbackPopUp = 5f;

    [Header("Efek")]
    [SerializeField] private TrailRenderer trail; // trail di prefab yang sama
    [SerializeField] private ParticleSystem fireEffect; // partikel api (child), dimatikan pas kena

    [Header("Efek Api (Boss saja)")]
    [SerializeField] private GameObject firePrefab; // drag Yellow-FireWood ke sini (isi di BossProjectile saja, peluru player/turret dikosongin)
    [SerializeField] private float fireScale = 0.6f; // ukuran api
    [SerializeField] private float fireEmissionRate = 60f; // partikel per detik (Yellow-FireWood aslinya cuma 12, makanya tipis)
    [SerializeField] private float fireStartSize = 0.7f; // ukuran tiap partikel api (makin gede makin tebal)
    [SerializeField] private int fireMaxParticles = 300; // batas partikel yang hidup barengan

    public int Damage => damage;

    private void Awake()
    {
        if (trail == null) trail = GetComponent<TrailRenderer>();

        // Pasang api dari prefab (tanpa drag prefab ke prefab):
        // Yellow-FireWood di-clone jadi child, lalu kayu + lampu dibuang, sisain partikelnya.
        if (firePrefab != null)
        {
            GameObject fire = Instantiate(firePrefab, transform);
            fire.transform.localPosition = Vector3.zero;
            fire.transform.localRotation = Quaternion.identity;
            fire.transform.localScale = Vector3.one * fireScale;
            foreach (Transform child in fire.transform)
            {
                if (child.GetComponent<ParticleSystem>() == null)
                    Destroy(child.gameObject);
            }

            // Bikin api bola lebih padat/tebal dari api unggun aslinya (cuma buat bola api ini, unggun di Level1 nggak ikut berubah).
            ParticleSystem ps = fire.GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                var emission = ps.emission;
                emission.rateOverTime = fireEmissionRate;
                var main = ps.main;
                main.startSize = fireStartSize;
                main.maxParticles = fireMaxParticles;
            }
        }

        if (fireEffect == null) fireEffect = GetComponentInChildren<ParticleSystem>();
    }

    public void Launch(Vector3 direction)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.linearVelocity = direction * speed;
        Destroy(gameObject, lifetime);
    }

    // Lempar bola api dengan busur gravitasi ke target.
    // flightTime = waktu tempuh (makin lama = busur makin tinggi).
    public void LaunchAt(Vector3 target, float flightTime)
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        Vector3 displacement = target - transform.position;
        Vector3 velocity = (displacement - 0.5f * Physics.gravity * flightTime * flightTime) / flightTime;
        rb.linearVelocity = velocity;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;

        if (((1 << other.gameObject.layer) & hitLayers) == 0) return;

        // Cari Health di objek yang kena (atau di parent-nya, kalau collider ada di child)
        Health health = other.GetComponent<Health>();
        if (health == null) health = other.GetComponentInParent<Health>();
        if (health != null) health.TakeDamage(damage);
        if (other.gameObject.layer == LayerMask.NameToLayer("Enemy")) AudioManager.Instance?.PlayHit();

        EnemyBase enemy = other.GetComponent<EnemyBase>();
        if (enemy == null) enemy = other.GetComponentInParent<EnemyBase>();
        if (enemy != null)
        {
            Rigidbody prb = GetComponent<Rigidbody>();
            Vector3 dir = prb != null ? prb.linearVelocity : Vector3.right;
            enemy.ApplyKnockback(dir);
        }

        PlayerMovement player = other.GetComponent<PlayerMovement>();
        if (player == null) player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
        {
            Rigidbody prb = GetComponent<Rigidbody>();
            Vector3 dir = prb != null ? prb.linearVelocity : Vector3.right;
            player.ApplyKnockback(dir, playerKnockbackForce, playerKnockbackPopUp);
        }

        // Matikan bola + collider, biarkan trail/partikel memudar dulu baru hancur
        MeshRenderer mesh = GetComponentInChildren<MeshRenderer>();
        if (mesh != null) mesh.enabled = false;
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (fireEffect != null) fireEffect.Stop();

        if (trail != null)
        {
            trail.emitting = false;
            Destroy(gameObject, trail.time);
        }
        else if (fireEffect != null)
        {
            Destroy(gameObject, 0.6f); // kasih waktu partikel api memudar
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
