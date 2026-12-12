using System;
using System.Collections.Concurrent;
using System.Text;
using UnityEngine;
using uPLibrary.Networking.M2Mqtt;
using uPLibrary.Networking.M2Mqtt.Messages;

public class MqttControllerTest : MonoBehaviour
{
    MqttClient client;
    ConcurrentQueue<string> antrean = new ConcurrentQueue<string>();
    int t1Sebelumnya = 0;

    [Serializable]
    class DataController
    {
        public int x;
        public int y;
        public int t1;
        public int t2;
        public float tilt;
    }

    void Start()
    {
        try
        {
            client = new MqttClient("broker.emqx.io");
            client.MqttMsgPublishReceived += TerimaPesan;
            string id = "bajax-unity-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            client.Connect(id);
            if (client.IsConnected)
            {
                Debug.Log("MQTT Unity sambung");
                client.Subscribe(new string[] { "bajax/controller" },
                                 new byte[] { MqttMsgBase.QOS_LEVEL_AT_MOST_ONCE });
            }
            else
            {
                Debug.LogError("MQTT Unity gagal sambung");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("MQTT Unity error: " + e.Message);
        }

        PlayerMovement pemain = FindFirstObjectByType<PlayerMovement>();
        if (pemain != null)
        {
            Health health = pemain.GetComponent<Health>();
            if (health != null)
            {
                health.OnDamaged.AddListener(_ => KirimEvent("damage"));
                health.OnDeath.AddListener(() => KirimEvent("mati"));
                Debug.Log("buzzer tersambung ke player");
            }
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
            DataController data = JsonUtility.FromJson<DataController>(pesan);
            if (data == null) continue;

            if (data.x < 1000) IoTInput.GerakX = 1f;
            else if (data.x > 3000) IoTInput.GerakX = -1f;
            else IoTInput.GerakX = 0f;

            if (data.t1 == 1 && t1Sebelumnya == 0) IoTInput.Lompat = true;
            t1Sebelumnya = data.t1;
            IoTInput.Tembak = data.t2 == 1;
        }
    }

    public void KirimEvent(string namaEvent)
    {
        if (client != null && client.IsConnected)
        {
            client.Publish("bajax/game/event", Encoding.UTF8.GetBytes(namaEvent));
            Debug.Log("kirim event ke wokwi: " + namaEvent);
        }
    }

    void OnGUI()
    {
        if (GUI.Button(new Rect(10, 10, 180, 40), "Kirim Damage"))
        {
            KirimEvent("damage");
        }
    }

    void OnDestroy()
    {
        if (client != null && client.IsConnected) client.Disconnect();
    }
}