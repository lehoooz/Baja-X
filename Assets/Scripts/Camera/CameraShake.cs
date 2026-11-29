using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Screen shake buat Main Camera. Dipasang di Main Camera.
/// Bekerja di Level1 (Cinemachine) maupun LevelBos (kamera statis).
/// Perbaikan: kamera statis tidak di-reset Cinemachine, jadi posisi awal
/// disimpan di awal shake dan dikembalikan pas shake selesai.
/// Otomatis nyambung ke Health player (cari GameObject "Player").
/// </summary>
[DefaultExecutionOrder(1000)] // LateUpdate jalan setelah CinemachineBrain
public class CameraShake : MonoBehaviour
{
    [Header("Shake")]
    [SerializeField] private float normalAmount = 0.3f;   // goyang pas kena hit
    [SerializeField] private float strongAmount = 0.6f;   // goyang kuat (boss slam / mati)
    [SerializeField] private float duration = 0.35f;      // lama goyang (detik)
    [SerializeField] private float rotationAmount = 1f;   // goyang rotasi (derajat, 0 = mati)

    [Header("Player (kosongin aja, auto-cari)")]
    [SerializeField] private Health playerHealth;

    private float timeLeft;
    private float currentAmount;
    private Vector3 basePos;
    private Quaternion baseRot;
    private bool hasBase;
    private CinemachineBrain brain;

    private void Awake()
    {
        brain = GetComponent<CinemachineBrain>();

        if (playerHealth == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
                playerHealth = player.GetComponent<Health>();
        }

        if (playerHealth != null)
            playerHealth.OnDamaged.AddListener(OnPlayerDamaged);
    }

    private void OnPlayerDamaged(int damage)
    {
        Shake();
    }

    // true kalau ada Virtual Camera aktif (Level1). Cinemachine yang atur posisi,
    // jadi offset nggak numpuk dan nggak perlu dikembalikan manual.
    private bool IsCinemachineDriving()
    {
        return brain != null && brain.ActiveVirtualCamera != null;
    }

    public void Shake()
    {
        StartShake(normalAmount, duration);
    }

    public void ShakeStrong()
    {
        StartShake(strongAmount, duration * 1.5f);
    }

    private void StartShake(float amount, float dur)
    {
        // kamera statis (LevelBos): simpan posisi awal sekali di awal shake
        if (!IsCinemachineDriving() && timeLeft <= 0f)
        {
            basePos = transform.position;
            baseRot = transform.rotation;
            hasBase = true;
        }

        currentAmount = amount;
        timeLeft = dur;
    }

    private void LateUpdate()
    {
        if (timeLeft <= 0f)
        {
            // shake selesai: kembalikan ke posisi awal (cuma buat kamera statis)
            if (hasBase && !IsCinemachineDriving())
            {
                transform.position = basePos;
                transform.rotation = baseRot;
                hasBase = false;
            }
            return;
        }

        timeLeft -= Time.deltaTime;
        float t = Mathf.Clamp01(timeLeft / duration);
        float amp = currentAmount * t * t;

        Vector3 offset = Random.insideUnitSphere * amp;
        offset.z = 0f; // jangan goyang maju-mundur
        float roll = rotationAmount > 0f
            ? (Random.value - 0.5f) * 2f * rotationAmount * t
            : 0f;

        if (IsCinemachineDriving())
        {
            // Level1: Cinemachine reset posisi tiap frame, tambah offset aja
            transform.position += offset;
            transform.rotation *= Quaternion.Euler(0f, 0f, roll);
        }
        else
        {
            // LevelBos (kamera statis): offset dari posisi awal, jangan numpuk
            transform.position = basePos + offset;
            transform.rotation = baseRot * Quaternion.Euler(0f, 0f, roll);
        }
    }
}