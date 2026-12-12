using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using uPLibrary.Networking.M2Mqtt;
using uPLibrary.Networking.M2Mqtt.Messages;

public class MultiplayerMqtt : MonoBehaviour
{
    [SerializeField] private Transform pemainLain;

    MqttClient client;
    ConcurrentQueue<string> antrean = new ConcurrentQueue<string>();
    Transform pemainSendiri;
    PlayerMovement movement;
    PlayerShoot shoot;
    Health healthSendiri;
    Animator animLain;
    int shootLayerLain = -1;
    float shootWeightLain = 0f;
    List<Health> daftarMusuh = new List<Health>();
    bool menerapkanEvent = false;
    int idSaya = 0;
    float kirimTimer = 0f;
    Vector3 targetPosisi;
    float targetHadap = 1f;
    float terakhirTerima = -10f;
    bool sudahAdaData = false;
    bool lainLari, lainLompat, lainDash, lainGantung, lainWallSlide, lainTembak;
    float lainAnimSpeed = 0f;

    [Serializable]
    class DataPemain
    {
        public string jenis = "posisi";
        public int id;
        public float x;
        public float y;
        public float z;
        public float hadap;
        public int hp;
        public int idMusuh = -1;
        public bool lari;
        public bool lompat;
        public bool dash;
        public bool gantung;
        public bool wallSlide;
        public bool tembak;
        public float animSpeed;
    }

    void Start()
    {
        movement = FindFirstObjectByType<PlayerMovement>();
        if (movement != null)
        {
            pemainSendiri = movement.transform;
            healthSendiri = movement.GetComponent<Health>();
            shoot = movement.GetComponent<PlayerShoot>();
        }
        if (pemainLain != null)
        {
            pemainLain.gameObject.SetActive(false);
            animLain = pemainLain.GetComponentInChildren<Animator>(true);
            if (animLain != null) shootLayerLain = animLain.GetLayerIndex("Shoot");
        }

        foreach (Health h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h != healthSendiri) daftarMusuh.Add(h);
        }
        daftarMusuh.Sort((a, b) =>
        {
            int bandingX = a.transform.position.x.CompareTo(b.transform.position.x);
            if (bandingX != 0) return bandingX;
            return a.transform.position.y.CompareTo(b.transform.position.y);
        });
        for (int i = 0; i < daftarMusuh.Count; i++)
        {
            int nomor = i;
            daftarMusuh[i].OnDeath.AddListener(() => MusuhMati(nomor));
        }
        Debug.Log("Multiplayer: " + daftarMusuh.Count + " musuh terdaftar buat sinkronisasi");
    }

    void MusuhMati(int nomor)
    {
        if (menerapkanEvent) return;
        if (idSaya == 0 || client == null || !client.IsConnected) return;
        DataPemain kirim = new DataPemain
        {
            jenis = "musuhMati",
            id = idSaya,
            idMusuh = nomor
        };
        client.Publish("bajax/multiplayer", Encoding.UTF8.GetBytes(JsonUtility.ToJson(kirim)));
        Debug.Log("Multiplayer: kirim event musuh " + nomor + " mati");
    }

    void Warnai(Transform target, Color warna)
    {
        if (target == null) return;
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material m in r.materials)
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
                else if (m.HasProperty("_Color")) m.color = warna;
            }
        }
    }

    void PilihPemain(int id)
    {
        idSaya = id;
        Color merah = new Color(1f, 0.25f, 0.25f);
        if (idSaya == 2) Warnai(pemainSendiri, merah);
        else Warnai(pemainLain, merah);
        try
        {
            client = new MqttClient("broker.emqx.io");
            client.MqttMsgPublishReceived += TerimaPesan;
            string clientId = "bajax-multi-" + id + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            client.Connect(clientId);
            if (client.IsConnected)
            {
                client.Subscribe(new string[] { "bajax/multiplayer" },
                                 new byte[] { MqttMsgBase.QOS_LEVEL_AT_MOST_ONCE });
                Debug.Log("Multiplayer sambung sebagai Pemain " + id);
            }
            else
            {
                Debug.LogError("Multiplayer gagal sambung");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Multiplayer error: " + e.Message);
        }
    }

    void TerimaPesan(object sender, MqttMsgPublishEventArgs e)
    {
        antrean.Enqueue(Encoding.UTF8.GetString(e.Message));
    }

    void Update()
    {
        string pesan;
        while (antrean.TryDequeue(out pesan))
        {
            DataPemain data = JsonUtility.FromJson<DataPemain>(pesan);
            if (data == null || data.id == idSaya) continue;
            if (data.jenis == "musuhMati")
            {
                if (data.idMusuh >= 0 && data.idMusuh < daftarMusuh.Count
                    && daftarMusuh[data.idMusuh] != null && !daftarMusuh[data.idMusuh].IsDead)
                {
                    menerapkanEvent = true;
                    daftarMusuh[data.idMusuh].Kill();
                    menerapkanEvent = false;
                    Debug.Log("Multiplayer: terima event musuh " + data.idMusuh + " mati");
                }
                continue;
            }
            targetPosisi = new Vector3(data.x, data.y, data.z);
            targetHadap = data.hadap;
            lainLari = data.lari;
            lainLompat = data.lompat;
            lainDash = data.dash;
            lainGantung = data.gantung;
            lainWallSlide = data.wallSlide;
            lainTembak = data.tembak;
            lainAnimSpeed = data.animSpeed;
            terakhirTerima = Time.time;
            sudahAdaData = true;
        }

        if (pemainLain != null && sudahAdaData)
        {
            bool pemainLainAktif = Time.time - terakhirTerima < 3f;
            if (pemainLain.gameObject.activeSelf != pemainLainAktif)
                pemainLain.gameObject.SetActive(pemainLainAktif);
            if (pemainLainAktif)
            {
                pemainLain.position = Vector3.Lerp(pemainLain.position, targetPosisi, 10f * Time.deltaTime);
                pemainLain.rotation = Quaternion.Euler(0f, targetHadap >= 0f ? 90f : -90f, 0f);
                if (animLain != null)
                {
                    animLain.SetBool("isRunning", lainLari);
                    animLain.SetFloat("animSpeed", lainAnimSpeed);
                    animLain.SetBool("isJumping", lainLompat);
                    animLain.SetBool("isDashing", lainDash);
                    animLain.SetBool("isHanging", lainGantung);
                    animLain.SetBool("isWallSliding", lainWallSlide);
                    if (shootLayerLain >= 0)
                    {
                        float targetWeight = lainTembak ? 1f : 0f;
                        shootWeightLain = Mathf.MoveTowards(shootWeightLain, targetWeight, Time.deltaTime * 5f);
                        animLain.SetLayerWeight(shootLayerLain, shootWeightLain);
                    }
                }
            }
        }

        if (idSaya == 0 || client == null || !client.IsConnected || pemainSendiri == null) return;
        kirimTimer -= Time.deltaTime;
        if (kirimTimer > 0f) return;
        kirimTimer = 0.1f;

        DataPemain kirim = new DataPemain
        {
            jenis = "posisi",
            id = idSaya,
            x = pemainSendiri.position.x,
            y = pemainSendiri.position.y,
            z = pemainSendiri.position.z,
            hadap = movement != null ? movement.LastMoveDirection.x : 1f,
            hp = healthSendiri != null ? healthSendiri.CurrentHealth : 0,
            lari = movement != null && movement.isMoving,
            lompat = movement != null && !movement.isGround && !movement.isDashing
                     && !movement.isGrabbingLedge && !movement.isWallSliding,
            dash = movement != null && movement.isDashing,
            gantung = movement != null && movement.isGrabbingLedge,
            wallSlide = movement != null && movement.isWallSliding,
            tembak = shoot != null && shoot.isShooting,
            animSpeed = movement != null ? movement.Speed / 5f : 0f
        };
        client.Publish("bajax/multiplayer", Encoding.UTF8.GetBytes(JsonUtility.ToJson(kirim)));
    }

    void OnGUI()
    {
        if (idSaya != 0) return;
        GUI.Label(new Rect(Screen.width / 2 - 100, 40, 200, 30), "Pilih pemain:");
        if (GUI.Button(new Rect(Screen.width / 2 - 160, 80, 140, 50), "Pemain 1"))
            PilihPemain(1);
        if (GUI.Button(new Rect(Screen.width / 2 + 20, 80, 140, 50), "Pemain 2"))
            PilihPemain(2);
    }

    void OnDestroy()
    {
        if (client != null && client.IsConnected) client.Disconnect();
    }
}