using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Quiz AR Baja-X versi 3D cartoon tema gelap kebakaran.
// Panel quiz world space, berdiri tegak di atas marker logo Baja-X (anak ImageTarget),
// jadi panel mengikuti posisi dan rotasi logo, bukan static di layar.
// Alur: scan logo -> panel judul + tombol MULAI muncul di logo -> tap MULAI
// -> soal -> jawab tap -> skor akhir -> MAIN LAGI.
// On Target Found -> MulaiQuiz, On Target Lost -> SembunyiQuiz.
public class QuizController : MonoBehaviour
{
    // ----- warna tema gelap kebakaran -----
    Color warnaPanel = new Color(0.10f, 0.07f, 0.06f, 0.97f);
    Color warnaGarisPanel = new Color(1f, 0.45f, 0.08f, 1f);
    Color warnaAksen = new Color(1f, 0.55f, 0.10f, 1f);
    Color warnaKuning = new Color(1f, 0.78f, 0.20f, 1f);
    Color warnaTombol = new Color(0.17f, 0.12f, 0.10f, 0.98f);
    Color warnaGarisTombol = new Color(0.85f, 0.42f, 0.12f, 1f);
    Color warnaBenar = new Color(0.13f, 0.58f, 0.28f, 0.98f);
    Color warnaGarisBenar = new Color(0.45f, 0.98f, 0.58f, 1f);
    Color warnaSalah = new Color(0.75f, 0.18f, 0.14f, 0.98f);
    Color warnaGarisSalah = new Color(1f, 0.55f, 0.5f, 1f);
    Color warnaAbu = new Color(0.85f, 0.78f, 0.72f, 1f);
    Color warnaGelap = new Color(0.16f, 0.05f, 0.01f, 1f);

    // ukuran panel 3D: canvas 880x1280 dikali skala ini, jadi sekitar 0,26 x 0,38 meter
    float skalaPanel = 0.00030f;

    // ----- sprite hasil generate -----
    Sprite spritePanel, spriteTombol, spriteBenar, spriteSalah, spritePill;
    Sprite spriteBarBg, spriteBarIsi, spriteBayangan, spriteApi, spriteGlow;

    // ----- data quiz -----
    class Soal
    {
        public string pertanyaan;
        public string[] pilihan;
        public int jawabanBenar; // 0=A, 1=B, 2=C, 3=D
        public Soal(string p, string[] pil, int benar)
        {
            pertanyaan = p;
            pilihan = pil;
            jawabanBenar = benar;
        }
    }

    List<Soal> daftarSoal = new List<Soal>();
    int soalSekarang = 0;
    int skor = 0;
    bool sudahJawab = false;
    enum Keadaan { BelumMulai, Quiz, Selesai }
    Keadaan keadaan = Keadaan.BelumMulai;

    // ----- UI -----
    GameObject panelHint;
    GameObject canvas3D;
    CanvasGroup grupCanvas3D;
    GameObject grupMulai, grupQuiz, grupAkhir;
    Text teksPertanyaan, teksHasil, teksSkor, teksProgres, teksSkorAkhir, teksPesanAkhir;
    Button[] tombolPilihan = new Button[4];
    Image[] gambarPilihan = new Image[4];
    Text[] teksPilihan = new Text[4];
    RectTransform isiBar;
    List<Transform> daftarApi = new List<Transform>();
    List<float> faseApi = new List<float>();

    void Awake()
    {
        BuatSprite();
        IsiSoal();
        BuatHint();
        BuatPanel3D();
    }

    void Update()
    {
        // api berkedip pelan
        for (int i = 0; i < daftarApi.Count; i++)
        {
            if (daftarApi[i] == null) continue;
            float t = Time.time * 9f + faseApi[i];
            daftarApi[i].localScale = new Vector3(
                1f - 0.05f * Mathf.Sin(t),
                1f + 0.07f * Mathf.Sin(t * 1.3f),
                1f);
        }
    }

    // ---------- sprite ----------
    Sprite BuatSpriteBulat(int ukuran, int radius, Color isi, Color garis, int tebalGaris)
    {
        Texture2D tex = new Texture2D(ukuran, ukuran);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < ukuran; y++)
        {
            for (int x = 0; x < ukuran; x++)
            {
                float dx = Mathf.Max(radius - x, x - (ukuran - 1 - radius), 0);
                float dy = Mathf.Max(radius - y, y - (ukuran - 1 - radius), 0);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                bool diDalam = dist <= radius;
                bool diGaris = x < tebalGaris || x >= ukuran - tebalGaris
                    || y < tebalGaris || y >= ukuran - tebalGaris
                    || dist > radius - tebalGaris;
                if (!diDalam) tex.SetPixel(x, y, Color.clear);
                else if (diGaris) tex.SetPixel(x, y, garis);
                else tex.SetPixel(x, y, isi);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, ukuran, ukuran), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    Sprite BuatSpriteApi(int ukuran)
    {
        Texture2D tex = new Texture2D(ukuran, ukuran);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < ukuran; y++)
        {
            float v = (float)y / (ukuran - 1); // 0 bawah, 1 atas
            float lebar = 0.42f * Mathf.Pow(1f - v, 0.55f);
            if (v < 0.12f) lebar *= Mathf.Sqrt(v / 0.12f);
            float pusat = 0.5f + 0.12f * v * v; // ujung api condong
            for (int x = 0; x < ukuran; x++)
            {
                float u = (float)x / (ukuran - 1);
                float d = Mathf.Abs(u - pusat);
                Color c = Color.clear;
                if (lebar > 0.001f && d < lebar)
                {
                    float t = d / lebar;
                    if (t > 0.88f) c = warnaGelap;
                    else if (t < 0.38f && v < 0.5f) c = new Color(1f, 0.9f, 0.45f, 1f);
                    else if (t < 0.68f) c = new Color(1f, 0.62f, 0.08f, 1f);
                    else c = new Color(0.92f, 0.32f, 0.04f, 1f);
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, ukuran, ukuran), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite BuatSpriteGlow(int ukuran)
    {
        Texture2D tex = new Texture2D(ukuran, ukuran);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < ukuran; y++)
        {
            for (int x = 0; x < ukuran; x++)
            {
                float dx = (float)x / (ukuran - 1) - 0.5f;
                float dy = (float)y / (ukuran - 1) - 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2f) * 0.5f;
                tex.SetPixel(x, y, new Color(1f, 0.45f, 0.08f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, ukuran, ukuran), new Vector2(0.5f, 0.5f), 100f);
    }

    void BuatSprite()
    {
        spritePanel = BuatSpriteBulat(160, 44, warnaPanel, warnaGarisPanel, 7);
        spriteTombol = BuatSpriteBulat(160, 40, warnaTombol, warnaGarisTombol, 5);
        spriteBenar = BuatSpriteBulat(160, 40, warnaBenar, warnaGarisBenar, 5);
        spriteSalah = BuatSpriteBulat(160, 40, warnaSalah, warnaGarisSalah, 5);
        spritePill = BuatSpriteBulat(256, 72, warnaAksen, warnaGelap, 7);
        spriteBarBg = BuatSpriteBulat(64, 16, new Color(0.15f, 0.10f, 0.08f, 0.95f), warnaGarisTombol, 3);
        spriteBarIsi = BuatSpriteBulat(64, 16, warnaAksen, warnaAksen, 3);
        spriteBayangan = BuatSpriteBulat(160, 44, new Color(0f, 0f, 0f, 0.45f), new Color(0f, 0f, 0f, 0.45f), 7);
        spriteApi = BuatSpriteApi(256);
        spriteGlow = BuatSpriteGlow(256);
    }

    void IsiSoal()
    {
        daftarSoal.Add(new Soal(
            "Apa tujuan utama di game Baja-X?",
            new string[] { "Mengumpulkan koin", "Mencari tahu siapa dalang di balik kebakaran", "Balapan", "Membangun kota" },
            1));
        daftarSoal.Add(new Soal(
            "Engine apa yang dipakai membuat Baja-X?",
            new string[] { "Unreal Engine", "Godot", "Unity", "RPG Maker" },
            2));
        daftarSoal.Add(new Soal(
            "Kemampuan apa saja yang dimiliki karakter di Baja-X?",
            new string[] { "Terbang dan berenang", "Dash, wall slide, wall jump, dan menembak", "Teleportasi", "Menghilang" },
            1));
        daftarSoal.Add(new Soal(
            "Berapa HP bos di Baja-X?",
            new string[] { "10", "20", "30", "100" },
            2));
        daftarSoal.Add(new Soal(
            "Baja-X pernah dipamerkan di acara apa?",
            new string[] { "i-fest", "Comic Con", "E3", "Gamescom" },
            0));
    }

    // ---------- helper UI ----------
    Text BuatTeks(Transform parent, string nama, string isi, int ukuran, Color warna, float tinggi, bool outline = false)
    {
        GameObject obj = new GameObject(nama);
        obj.transform.SetParent(parent, false);
        Text t = obj.AddComponent<Text>();
        t.text = isi;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = ukuran;
        t.color = warna;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (outline)
        {
            Outline o = obj.AddComponent<Outline>();
            o.effectColor = warnaGelap;
            o.effectDistance = new Vector2(3f, -3f);
            Shadow s = obj.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.55f);
            s.effectDistance = new Vector2(4f, -5f);
        }
        if (tinggi > 0)
        {
            LayoutElement le = obj.AddComponent<LayoutElement>();
            le.preferredHeight = tinggi;
        }
        return t;
    }

    void BuatSpacer(Transform parent)
    {
        GameObject obj = new GameObject("Spacer");
        obj.transform.SetParent(parent, false);
        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.flexibleHeight = 1f;
        le.preferredHeight = 0f;
    }

    GameObject BuatGrup(Transform parent, string nama)
    {
        GameObject grup = new GameObject(nama);
        grup.transform.SetParent(parent, false);
        VerticalLayoutGroup layout = grup.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        LayoutElement le = grup.AddComponent<LayoutElement>();
        le.flexibleHeight = 1f;
        le.preferredHeight = 0f;
        return grup;
    }

    void AturWarnaTombol(Button btn)
    {
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = Color.white;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
    }

    Button BuatTombolPill(Transform parent, string label, float tinggi, int ukuranFont)
    {
        GameObject btnObj = new GameObject("Button" + label);
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.AddComponent<Image>();
        img.sprite = spritePill;
        img.type = Image.Type.Sliced;
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        AturWarnaTombol(btn);
        LayoutElement le = btnObj.AddComponent<LayoutElement>();
        le.preferredHeight = tinggi;
        Text teks = BuatTeks(btnObj.transform, "Label", label, ukuranFont, Color.white, 0, true);
        teks.fontStyle = FontStyle.Bold;
        RectTransform rt = teks.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return btn;
    }

    Image BuatApi(Transform parent, string nama, float tinggi)
    {
        GameObject obj = new GameObject(nama);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.sprite = spriteApi;
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (tinggi > 0)
        {
            LayoutElement le = obj.AddComponent<LayoutElement>();
            le.preferredHeight = tinggi;
        }
        daftarApi.Add(obj.transform);
        faseApi.Add(Random.Range(0f, 6.28f));
        return img;
    }

    // ---------- hint di layar sebelum logo terdeteksi ----------
    void BuatHint()
    {
        GameObject canvasObj = new GameObject("HintCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        // tanpa GraphicRaycaster, biar tap tembus ke panel 3D

        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        panelHint = new GameObject("HintPanel");
        panelHint.transform.SetParent(canvasObj.transform, false);
        Image img = panelHint.AddComponent<Image>();
        img.sprite = spritePanel;
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        RectTransform rt = panelHint.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.08f, 0.36f);
        rt.anchorMax = new Vector2(0.92f, 0.64f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        VerticalLayoutGroup layout = panelHint.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(48, 48, 40, 40);
        layout.spacing = 16;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        BuatApi(panelHint.transform, "HintApi", 130);
        Text judul = BuatTeks(panelHint.transform, "HintTitle",
            "<color=#FFC733>QUIZ</color> <color=#FF8C1F>BAJA-X</color>", 72, Color.white, 96, true);
        judul.fontStyle = FontStyle.Bold;
        BuatTeks(panelHint.transform, "HintText", "Arahkan kamera ke logo Baja-X", 50, Color.white, 84);
        BuatTeks(panelHint.transform, "HintSub", "Panel quiz akan muncul di atas logonya", 38, warnaAbu, 56);
    }

    // ---------- panel 3D di atas logo ----------
    void BuatPanel3D()
    {
        GameObject target = GameObject.Find("ImageTarget");
        Transform induk = target != null ? target.transform : transform;

        canvas3D = new GameObject("QuizCanvas3D");
        canvas3D.transform.SetParent(induk, false);
        // Panel berdiri tegak menghadap penonton, mengikuti arah logo, melayang sedikit di depan logo.
        // Sumbu ImageTarget Vuforia: X ke kanan gambar, Y ke bawah gambar, Z masuk ke gambar.
        // Rotasi 170 derajat X membalik panel menghadap depan dengan tulisan normal,
        // miring sedikit ke belakang seperti papan tanda.
        canvas3D.transform.localPosition = new Vector3(0f, 0f, -0.05f);
        canvas3D.transform.localRotation = Quaternion.Euler(170f, 0f, 0f);
        canvas3D.transform.localScale = Vector3.one * skalaPanel;

        Canvas canvas = canvas3D.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        Camera kamera = Camera.main;
        if (kamera == null) kamera = FindAnyObjectByType<Camera>();
        canvas.worldCamera = kamera;
        CanvasScaler scaler = canvas3D.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        canvas3D.AddComponent<GraphicRaycaster>();
        grupCanvas3D = canvas3D.AddComponent<CanvasGroup>();

        RectTransform crt = canvas3D.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(880, 1280);

        // glow api di belakang panel
        GameObject glowObj = new GameObject("Glow");
        glowObj.transform.SetParent(canvas3D.transform, false);
        Image glow = glowObj.AddComponent<Image>();
        glow.sprite = spriteGlow;
        glow.raycastTarget = false;
        RectTransform grt = glowObj.GetComponent<RectTransform>();
        grt.sizeDelta = new Vector2(1200, 1600);
        grt.anchoredPosition = Vector2.zero;

        // bayangan panel
        GameObject bayanganObj = new GameObject("Bayangan");
        bayanganObj.transform.SetParent(canvas3D.transform, false);
        Image bayangan = bayanganObj.AddComponent<Image>();
        bayangan.sprite = spriteBayangan;
        bayangan.type = Image.Type.Sliced;
        bayangan.raycastTarget = false;
        RectTransform brt = bayanganObj.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(30, 2);
        brt.offsetMax = new Vector2(-2, -30);

        // panel utama
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvas3D.transform, false);
        Image panelImg = panel.AddComponent<Image>();
        panelImg.sprite = spritePanel;
        panelImg.type = Image.Type.Sliced;
        panelImg.raycastTarget = false;
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = new Vector2(16, 16);
        prt.offsetMax = new Vector2(-16, -16);
        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(44, 44, 36, 36);
        layout.spacing = 18;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        Text judul = BuatTeks(panel.transform, "Title",
            "<color=#FFC733>QUIZ</color> <color=#FF8C1F>BAJA-X</color>", 68, Color.white, 82, true);
        judul.fontStyle = FontStyle.Bold;

        // ----- grup mulai -----
        grupMulai = BuatGrup(panel.transform, "GrupMulai");
        BuatSpacer(grupMulai.transform);
        BuatApi(grupMulai.transform, "ApiBesar", 300);
        BuatTeks(grupMulai.transform, "Deskripsi",
            "Seberapa kenal kamu dengan Baja-X? Jawab 5 soal tentang gamenya!", 42, warnaAbu, 150);
        Button tombolMulai = BuatTombolPill(grupMulai.transform, "MULAI", 150, 58);
        tombolMulai.onClick.AddListener(MulaiDariTombol);
        BuatSpacer(grupMulai.transform);

        // ----- grup quiz -----
        grupQuiz = BuatGrup(panel.transform, "GrupQuiz");

        GameObject barisAtas = new GameObject("TopRow");
        barisAtas.transform.SetParent(grupQuiz.transform, false);
        HorizontalLayoutGroup barisLayout = barisAtas.AddComponent<HorizontalLayoutGroup>();
        barisLayout.childControlWidth = true;
        barisLayout.childControlHeight = true;
        barisLayout.childForceExpandWidth = true;
        barisLayout.childForceExpandHeight = true;
        LayoutElement barisLE = barisAtas.AddComponent<LayoutElement>();
        barisLE.preferredHeight = 52;
        teksProgres = BuatTeks(barisAtas.transform, "ProgressText", "Soal 1 dari 5", 38, warnaAbu, 0);
        teksProgres.alignment = TextAnchor.MiddleLeft;
        teksSkor = BuatTeks(barisAtas.transform, "ScoreText", "Skor: 0", 38, warnaAbu, 0);
        teksSkor.alignment = TextAnchor.MiddleRight;

        GameObject wadahBar = new GameObject("ProgressBarBg");
        wadahBar.transform.SetParent(grupQuiz.transform, false);
        Image barBg = wadahBar.AddComponent<Image>();
        barBg.sprite = spriteBarBg;
        barBg.type = Image.Type.Sliced;
        barBg.raycastTarget = false;
        LayoutElement barLE = wadahBar.AddComponent<LayoutElement>();
        barLE.preferredHeight = 24;
        GameObject isiBarObj = new GameObject("ProgressBarFill");
        isiBarObj.transform.SetParent(wadahBar.transform, false);
        Image barIsi = isiBarObj.AddComponent<Image>();
        barIsi.sprite = spriteBarIsi;
        barIsi.type = Image.Type.Sliced;
        barIsi.raycastTarget = false;
        isiBar = isiBarObj.GetComponent<RectTransform>();
        isiBar.anchorMin = new Vector2(0f, 0f);
        isiBar.anchorMax = new Vector2(0.2f, 1f);
        isiBar.offsetMin = new Vector2(3, 3);
        isiBar.offsetMax = new Vector2(-3, -3);

        teksPertanyaan = BuatTeks(grupQuiz.transform, "QuestionText", "Pertanyaan", 52, Color.white, 232);
        teksPertanyaan.fontStyle = FontStyle.Bold;

        string[] huruf = { "A", "B", "C", "D" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            GameObject btnObj = new GameObject("Button" + huruf[i]);
            btnObj.transform.SetParent(grupQuiz.transform, false);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.sprite = spriteTombol;
            btnImg.type = Image.Type.Sliced;
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            AturWarnaTombol(btn);
            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.preferredHeight = 138;
            Text label = BuatTeks(btnObj.transform, "Label", huruf[i], 44, Color.white, 0);
            RectTransform lrt = label.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(34, 0);
            lrt.offsetMax = new Vector2(-34, 0);
            label.alignment = TextAnchor.MiddleLeft;
            tombolPilihan[i] = btn;
            gambarPilihan[i] = btnImg;
            teksPilihan[i] = label;
            btn.onClick.AddListener(() => Jawab(idx));
        }

        teksHasil = BuatTeks(grupQuiz.transform, "ResultText", "", 52, Color.white, 84, true);
        teksHasil.fontStyle = FontStyle.Bold;

        // ----- grup akhir -----
        grupAkhir = BuatGrup(panel.transform, "GrupAkhir");
        BuatSpacer(grupAkhir.transform);
        Text selesai = BuatTeks(grupAkhir.transform, "SelesaiTitle", "Quiz Selesai!", 64, warnaKuning, 88, true);
        selesai.fontStyle = FontStyle.Bold;
        teksSkorAkhir = BuatTeks(grupAkhir.transform, "FinalScore", "0 / 5", 140, warnaAksen, 190, true);
        teksSkorAkhir.fontStyle = FontStyle.Bold;
        teksPesanAkhir = BuatTeks(grupAkhir.transform, "FinalMessage", "", 44, Color.white, 150);
        Button tombolLagi = BuatTombolPill(grupAkhir.transform, "MAIN LAGI", 150, 54);
        tombolLagi.onClick.AddListener(MulaiDariTombol);
        BuatSpacer(grupAkhir.transform);

        // api kecil di sudut atas panel
        BuatApiSudut(new Vector2(-424, 624));
        BuatApiSudut(new Vector2(424, 624));

        grupQuiz.SetActive(false);
        grupAkhir.SetActive(false);
        canvas3D.SetActive(false);
    }

    void BuatApiSudut(Vector2 posisi)
    {
        Image api = BuatApi(canvas3D.transform, "ApiSudut", 0);
        RectTransform rt = api.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(96, 124);
        rt.anchoredPosition = posisi;
    }

    // ---------- alur quiz ----------
    // Dipanggil Vuforia lewat On Target Found saat logo terdeteksi
    public void MulaiQuiz()
    {
        panelHint.SetActive(false);
        canvas3D.SetActive(true);
        if (keadaan != Keadaan.Quiz)
        {
            keadaan = Keadaan.BelumMulai;
            grupMulai.SetActive(true);
            grupQuiz.SetActive(false);
            grupAkhir.SetActive(false);
        }
        StartCoroutine(AnimasiPanelMasuk());
    }

    // Dipanggil Vuforia lewat On Target Lost saat logo hilang dari kamera
    public void SembunyiQuiz()
    {
        canvas3D.SetActive(false);
        panelHint.SetActive(true);
    }

    void MulaiDariTombol()
    {
        keadaan = Keadaan.Quiz;
        soalSekarang = 0;
        skor = 0;
        grupMulai.SetActive(false);
        grupAkhir.SetActive(false);
        grupQuiz.SetActive(true);
        TampilSoal();
    }

    void TampilSoal()
    {
        sudahJawab = false;
        Soal s = daftarSoal[soalSekarang];
        teksPertanyaan.text = s.pertanyaan;
        string[] huruf = { "A", "B", "C", "D" };
        for (int i = 0; i < 4; i++)
        {
            tombolPilihan[i].interactable = true;
            gambarPilihan[i].sprite = spriteTombol;
            teksPilihan[i].text = "<color=#FF8C1F><b>" + huruf[i] + ".</b></color>  " + s.pilihan[i];
        }
        teksHasil.text = "";
        teksHasil.color = Color.white;
        teksSkor.text = "Skor: " + skor;
        teksProgres.text = "Soal " + (soalSekarang + 1) + " dari " + daftarSoal.Count;
        isiBar.anchorMax = new Vector2((float)(soalSekarang + 1) / daftarSoal.Count, 1f);
    }

    void Jawab(int pilihan)
    {
        if (keadaan != Keadaan.Quiz || sudahJawab) return;
        if (soalSekarang >= daftarSoal.Count) return;
        sudahJawab = true;
        int benarIdx = daftarSoal[soalSekarang].jawabanBenar;
        bool benar = (pilihan == benarIdx);
        if (benar) skor++;
        for (int i = 0; i < 4; i++)
        {
            tombolPilihan[i].interactable = false;
            if (i == benarIdx) gambarPilihan[i].sprite = spriteBenar;
            else if (i == pilihan) gambarPilihan[i].sprite = spriteSalah;
        }
        teksHasil.text = benar ? "Benar!" : "Salah! Jawaban benar: " + (char)('A' + benarIdx);
        teksHasil.color = benar ? new Color(0.45f, 0.98f, 0.58f) : new Color(1f, 0.55f, 0.5f);
        teksSkor.text = "Skor: " + skor;
        StartCoroutine(AnimasiPop(teksHasil.transform));
        Invoke(nameof(SoalBerikutnya), 2f);
    }

    void SoalBerikutnya()
    {
        soalSekarang++;
        if (soalSekarang >= daftarSoal.Count)
        {
            keadaan = Keadaan.Selesai;
            grupQuiz.SetActive(false);
            grupAkhir.SetActive(true);
            teksSkorAkhir.text = skor + " / " + daftarSoal.Count;
            string pesan;
            if (skor == daftarSoal.Count) pesan = "Sempurna! Kamu kenal Baja-X banget";
            else if (skor >= 3) pesan = "Hebat! Sedikit lagi sempurna";
            else if (skor >= 1) pesan = "Bagus, coba lagi buat skor sempurna";
            else pesan = "Belum beruntung, coba lagi ya";
            teksPesanAkhir.text = pesan;
            StartCoroutine(AnimasiPop(teksSkorAkhir.transform));
        }
        else
        {
            TampilSoal();
        }
    }

    // ---------- animasi ----------
    IEnumerator AnimasiPanelMasuk()
    {
        float t = 0f;
        grupCanvas3D.alpha = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.35f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            grupCanvas3D.alpha = e;
            float skala = skalaPanel * Mathf.Lerp(0.82f, 1f, e);
            canvas3D.transform.localScale = Vector3.one * skala;
            yield return null;
        }
        grupCanvas3D.alpha = 1f;
        canvas3D.transform.localScale = Vector3.one * skalaPanel;
    }

    IEnumerator AnimasiPop(Transform target)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.25f;
            float skala = 1f + 0.18f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            target.localScale = Vector3.one * skala;
            yield return null;
        }
        target.localScale = Vector3.one;
    }
}
