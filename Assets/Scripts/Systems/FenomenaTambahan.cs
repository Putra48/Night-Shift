using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Fenomena F04, F05, F07 (GDD): hanya Level 2 dan 3 (Level 1 hanya F01-F03). Dibuat otomatis, tidak perlu dipasang di scene.
//   F04 suara langkah dari area kosong : periksa sumber suara (tahan E). Palsu atau nyata.
//   F05 alarm chiller                  : alarm berbunyi di chiller, periksa (tahan E). Palsu atau nyata.
//   F07 jejak entity                   : jejak basah mengikuti rute entity (lewat TileNav). Selalu nyata.
//                                        Setelah diperiksa muncul petunjuk posisi entity.
// Palsu: +5 skor, "Ternyata bukan apa-apa" (R06). Nyata: kehadiran entity +25 (R07).
// Titik F04 dan F07 selalu di lantai yang bisa dijangkau pemain (tidak di dalam dinding).
// Fenomena yang tidak diperiksa menghilang sendiri setelah "umurFenomena" detik, tanpa penalti.
public class FenomenaTambahan : MonoBehaviour
{
    [Header("Aktifkan")]
    public bool f04Suara = true;
    public bool f05Alarm = true;
    public bool f07Jejak = true;

    [Header("Tugas periksa")]
    public float holdSeconds = 2f;
    public float umurFenomena = 150f;       // detik game

    [Header("F04 suara langkah")]
    public string klipLangkah = "sfx_langkah_tangga";
    public float jarakDengar = 26f;
    public int ulangSuara = 3;
    public Vector2 jedaUlang = new Vector2(6f, 9f);

    [Header("F05 alarm chiller")]
    [Range(0f, 1f)] public float volumeAlarm = 0.6f;
    public float jarakAlarm = 30f;

    [Header("F07 jejak")]
    public int jumlahJejak = 5;
    public float jarakJejak = 0.9f;

    [Header("Tes cepat (saat Play)")]
    public bool tesF04Nyata;
    public bool tesF04Palsu;
    public bool tesF05;
    public bool tesF07;

    class Aktif
    {
        public int tipe;                    // 4, 5, atau 7
        public TaskEntry task;
        public bool nyata;
        public float umur;
        public List<GameObject> objek = new List<GameObject>();
        public AudioSource sumber;          // F05
        public Vector2 titik;               // F04
        public int sisaUlang;               // F04
        public float jedaBerikut;           // F04
    }

    class Berkedip
    {
        public SpriteRenderer sr;
        public float umur;                  // < 0 = terus berkedip sampai objeknya dihapus
    }

    readonly List<Aktif> aktif = new List<Aktif>();
    readonly List<Berkedip> kedipan = new List<Berkedip>();
    readonly List<Transform> chiller = new List<Transform>();
    Transform player;
    float t4, t5, t7;

    static Sprite sJejak, sTitik;
    static AudioClip klipAlarm;

    // ================= Pembuatan otomatis =================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySpawn();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { TrySpawn(); }

    static int HitungLevel()
    {
        string n = SceneManager.GetActiveScene().name;
        if (n.Length > 5 && n.StartsWith("Level") && char.IsDigit(n[5])) return n[5] - '0';
        return GameSession.Level;
    }

    static void TrySpawn()
    {
        if (FindFirstObjectByType<ShiftClock>() == null) return;
        if (FindFirstObjectByType<LightZone>() == null) return;
        if (FindFirstObjectByType<FenomenaTambahan>() != null) return;
        if (HitungLevel() < 2) return;
        new GameObject("FenomenaTambahan").AddComponent<FenomenaTambahan>();
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        CariChiller();
        t4 = Random.Range(60f, 90f);
        t5 = Random.Range(80f, 110f);
        t7 = Random.Range(100f, 140f);
    }

    void CariChiller()
    {
        chiller.Clear();
        foreach (var s in FindObjectsByType<TaskSpot>(FindObjectsSortMode.None))
            if (s.kind != TaskSpot.Kind.Stok && s.kind != TaskSpot.Kind.Rak) chiller.Add(s.transform);
        if (chiller.Count == 0)
            foreach (var n in new[] { "Chiller1", "Chiller2", "Chiller3" })
            {
                var g = GameObject.Find(n);
                if (g != null) chiller.Add(g.transform);
            }
    }

    // ================= Update =================

    void Update()
    {
        var clock = ShiftClock.I;
        if (clock == null || clock.Finished || ShiftResult.Ended || player == null) return;
        float dt = Time.deltaTime * Mathf.Max(0.01f, clock.speedMultiplier);

        UpdateKedipan();
        UpdateAktif(dt);

        if (tesF04Nyata) { tesF04Nyata = false; MulaiF04(true); }
        if (tesF04Palsu) { tesF04Palsu = false; MulaiF04(false); }
        if (tesF05) { tesF05 = false; MulaiF05(Random.value < 0.5f); }
        if (tesF07) { tesF07 = false; MulaiF07(); }

        string ph = clock.Phase;
        if (ph == "NORMAL") return;     // fase Normal hanya fenomena ringan

        if (f04Suara)
        {
            t4 -= dt;
            if (t4 <= 0f)
            {
                t4 = Jeda(ph, 1f);
                if (!Ada(4) && !MulaiF04(Random.value < LightPhenomenon.RealChance(ph))) t4 = 15f;
            }
        }
        if (f05Alarm)
        {
            t5 -= dt;
            if (t5 <= 0f)
            {
                t5 = Jeda(ph, 1.2f);
                if (!Ada(5)) MulaiF05(Random.value < LightPhenomenon.RealChance(ph));
            }
        }
        if (f07Jejak)
        {
            t7 -= dt;
            if (t7 <= 0f)
            {
                t7 = Jeda(ph, 1.5f);
                if (!Ada(7) && !MulaiF07()) t7 = 20f;   // belum ada entity yang bisa ditunjuk: coba lagi sebentar lagi
            }
        }
    }

    static float Jeda(string ph, float faktor)
    {
        float a, b;
        switch (ph)
        {
            case "SUSPICIOUS": a = 90f; b = 130f; break;
            case "DANGEROUS":  a = 60f; b = 90f;  break;
            default:           a = 40f; b = 65f;  break;
        }
        return Random.Range(a, b) * faktor;
    }

    bool Ada(int tipe)
    {
        foreach (var a in aktif) if (a.tipe == tipe) return true;
        return false;
    }

    void UpdateAktif(float dt)
    {
        for (int i = aktif.Count - 1; i >= 0; i--)
        {
            var a = aktif[i];

            if (!TaskBoard.Tasks.Contains(a.task))      // diperiksa pemain
            {
                Selesai(a);
                Hapus(a, false);
                aktif.RemoveAt(i);
                continue;
            }

            a.umur -= dt;
            if (a.umur <= 0f)                           // tidak diperiksa: hilang sendiri, tanpa penalti
            {
                Hapus(a, true);
                aktif.RemoveAt(i);
                continue;
            }

            if (a.tipe == 4) UlangSuara(a);
            else if (a.tipe == 5) AturVolumeAlarm(a);
        }
    }

    void Hapus(Aktif a, bool hapusTask)
    {
        if (a.sumber != null) a.sumber.Stop();
        foreach (var go in a.objek) if (go != null) Destroy(go);
        a.objek.Clear();
        if (hapusTask && a.task != null) TaskBoard.Complete(a.task);
    }

    void OnDestroy()
    {
        foreach (var a in aktif) Hapus(a, true);
        aktif.Clear();
    }

    TaskEntry BuatTask(string judul, string tahap, Transform target, string jenis)
    {
        var t = new TaskEntry
        {
            title = judul,
            remaining = 9999f,                // tanpa timer, tanpa penalti
            kind = jenis,
            external = false,
            stageNames = new[] { tahap },
            stageTargets = new[] { target },
            stageHold = new[] { holdSeconds },
            stage = 0
        };
        TaskBoard.Tasks.Insert(0, t);
        return t;
    }

    // ================= Hasil periksa =================

    void Selesai(Aktif a)
    {
        ShiftStats.PhenomenaChecked++;

        if (a.tipe == 7)
        {
            EntityAI.AddPresence(25f);       // F07 selalu nyata (R07)
            PetunjukEntitas();
            return;
        }

        if (a.nyata)
        {
            EntityAI.AddPresence(25f);       // R07
            NightHUD.Say("Ada yang tidak beres...", 3f);
        }
        else
        {
            ShiftStats.Score += 5;           // R06
            NightHUD.Say("Ternyata bukan apa-apa.  +5", 3f);
        }
    }

    // ================= F04: suara dari area kosong =================

    bool MulaiF04(bool nyata)
    {
        Vector2 p;
        if (!PilihTitik(6f, 28f, true, out p)) return false;

        var go = new GameObject("SumberSuara");
        go.transform.position = p;

        var a = new Aktif
        {
            tipe = 4, nyata = nyata, umur = umurFenomena, titik = p,
            sisaUlang = ulangSuara, jedaBerikut = Random.Range(jedaUlang.x, jedaUlang.y)
        };
        a.objek.Add(go);
        a.task = BuatTask("Periksa suara", "Periksa sumber suara", go.transform, "suara");
        aktif.Add(a);

        PutarLangkah(p);
        ShiftStats.PhenomenaTotal++;
        NightHUD.Say("Terdengar langkah kaki dari area yang kosong...", 4f);
        return true;
    }

    void UlangSuara(Aktif a)
    {
        if (a.sisaUlang <= 0) return;
        a.jedaBerikut -= Time.deltaTime;
        if (a.jedaBerikut > 0f) return;
        a.sisaUlang--;
        a.jedaBerikut = Random.Range(jedaUlang.x, jedaUlang.y);
        PutarLangkah(a.titik);
    }

    void PutarLangkah(Vector2 p)
    {
        AudioManager.EfekDi(klipLangkah, new Vector3(p.x, p.y, 0f), jarakDengar, 1f, 0.25f);
    }

    // ================= F05: alarm chiller =================

    bool MulaiF05(bool nyata)
    {
        if (chiller.Count == 0) CariChiller();
        if (chiller.Count == 0) return false;

        var c = chiller[Random.Range(0, chiller.Count)];
        var go = new GameObject("AlarmChiller");
        go.transform.position = c.position;

        var src = go.AddComponent<AudioSource>();
        src.clip = KlipAlarm();
        src.loop = true;
        src.spatialBlend = 0f;
        src.playOnAwake = false;
        src.volume = 0f;
        src.Play();

        // lampu alarm merah berkedip di atas chiller
        var lamp = new GameObject("LampuAlarm");
        lamp.transform.SetParent(go.transform, false);
        lamp.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        var sr = lamp.AddComponent<SpriteRenderer>();
        sr.sprite = Titik();
        sr.sortingOrder = 4300;
        sr.color = new Color(1f, 0.1f, 0.1f, 1f);
        kedipan.Add(new Berkedip { sr = sr, umur = -1f });

        var a = new Aktif { tipe = 5, nyata = nyata, umur = umurFenomena, sumber = src };
        a.objek.Add(go);
        a.task = BuatTask("Cek alarm chiller", "Periksa alarm chiller", c, "alarm");
        aktif.Add(a);

        ShiftStats.PhenomenaTotal++;
        NightHUD.Say("Alarm chiller berbunyi!", 4f);
        return true;
    }

    void AturVolumeAlarm(Aktif a)
    {
        if (a.sumber == null || a.objek.Count == 0 || a.objek[0] == null) return;
        float d = Vector2.Distance(player.position, a.objek[0].transform.position);
        float k = Mathf.Clamp01(1f - d / Mathf.Max(1f, jarakAlarm));
        a.sumber.volume = Mathf.Lerp(0.12f, 1f, k * k) * volumeAlarm
                          * AudioManager.VolumeUtama * AudioManager.VolumeEfek;
    }

    // Bunyi alarm dibuat lewat kode (dua nada bergantian), jadi tidak perlu file suara
    static AudioClip KlipAlarm()
    {
        if (klipAlarm != null) return klipAlarm;
        const int sr = 22050;
        int n = (int)(sr * 1.2f);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float seg = t % 0.6f;
            int idx = seg < 0.3f ? 0 : 1;
            float lokal = seg - idx * 0.3f;
            bool nyala = lokal < 0.18f;
            float env = nyala ? Mathf.Clamp01(Mathf.Min(lokal / 0.01f, (0.18f - lokal) / 0.02f)) : 0f;
            float f = idx == 0 ? 880f : 1175f;
            float w = 2f * Mathf.PI * f * t;
            data[i] = (Mathf.Sin(w) + 0.33f * Mathf.Sin(3f * w)) * 0.6f * env * 0.5f;
        }
        klipAlarm = AudioClip.Create("AlarmChiller", n, 1, sr, false);
        klipAlarm.SetData(data, 0);
        return klipAlarm;
    }

    // ================= F07: jejak entity =================

    // Jejak mengikuti rute jalan dari titik awal menuju entity terdekat (rute yang sama dengan pathfinding entity),
    // jadi selalu jatuh di lantai yang bisa dilalui, tidak menembus dinding.
    bool MulaiF07()
    {
        var e = EntitasTerdekat();
        if (e == null) return false;

        for (int coba = 0; coba < 6; coba++)
        {
            Vector2 p;
            if (!PilihTitik(5f, 14f, true, out p)) return false;
            if (!Bebas(p, 0.5f)) continue;

            var garis = Jalur(p, e.transform.position);
            if (garis == null) continue;

            var titik = TitikSepanjang(garis, jarakJejak, Mathf.Max(3, jumlahJejak));
            if (titik.Count < 3) continue;

            var a = new Aktif { tipe = 7, nyata = true, umur = umurFenomena };
            Transform pertama = null;
            for (int i = 0; i < titik.Count; i++)
            {
                Vector2 arah = i < titik.Count - 1 ? titik[i + 1] - titik[i] : titik[i] - titik[i - 1];
                if (arah.sqrMagnitude < 0.0001f) arah = Vector2.up;
                arah.Normalize();
                Vector2 sisi = new Vector2(-arah.y, arah.x);
                Vector2 q = titik[i] + sisi * (i % 2 == 0 ? 0.2f : -0.2f);
                float sudut = Mathf.Atan2(arah.y, arah.x) * Mathf.Rad2Deg - 90f;

                var go = new GameObject("Jejak");
                go.transform.position = q;
                go.transform.rotation = Quaternion.Euler(0f, 0f, sudut);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Jejak();
                sr.sortingOrder = Mathf.RoundToInt(-q.y * 10f);
                a.objek.Add(go);
                if (pertama == null) pertama = go.transform;
            }
            a.task = BuatTask("Periksa jejak basah", "Periksa jejak basah", pertama, "jejak");
            aktif.Add(a);

            ShiftStats.PhenomenaTotal++;
            NightHUD.Say("Ada jejak basah di lantai...", 4f);
            return true;
        }
        return false;
    }

    void PetunjukEntitas()
    {
        var e = EntitasTerdekat();
        if (e == null)
        {
            NightHUD.Say("Jejaknya sudah lama. Tidak ada apa-apa di dekat sini.", 4f);
            return;
        }
        Vector2 ep = e.transform.position;
        Vector2 d = ep - (Vector2)player.position;
        string arah = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0f ? "kanan" : "kiri") : (d.y > 0f ? "atas" : "bawah");
        NightHUD.Say("Jejak mengarah ke " + NamaZona(ep) + " (" + arah + "), jarak " +
                     Mathf.RoundToInt(d.magnitude) + " tile.", 5f);

        // titik merah berkedip 3 detik di posisi entity
        var go = new GameObject("PetunjukEntity");
        go.transform.position = new Vector3(ep.x, ep.y + 1.4f, 0f);
        go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Titik();
        sr.sortingOrder = 4700;
        sr.color = new Color(1f, 0.1f, 0.1f, 1f);
        kedipan.Add(new Berkedip { sr = sr, umur = 3f });
        Destroy(go, 3f);
    }

    EntityAI EntitasTerdekat()
    {
        EntityAI best = null;
        float bd = float.MaxValue;
        bool lantaiPemain = DiBasement(player.position);
        foreach (var e in EntityAI.Semua)
        {
            if (e == null || e.Current == EntityAI.State.Dormant) continue;
            if (DiBasement(e.transform.position) != lantaiPemain) continue;
            float d = Vector2.Distance(e.transform.position, player.position);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    // ================= Titik, rute, dan zona =================

    static bool ZonaBasement(LightZone z)
    {
        string a = (z.zoneName ?? "").ToLower();
        string b = z.name.ToLower();
        return a.Contains("bawah") || a.Contains("basement") || b.Contains("bawah") || b.Contains("basement");
    }

    static bool Dalam(LightZone z, Vector2 p)
    {
        Vector2 c = z.transform.position;
        return Mathf.Abs(p.x - c.x) <= z.size.x * 0.5f && Mathf.Abs(p.y - c.y) <= z.size.y * 0.5f;
    }

    static bool DiBasement(Vector2 p)
    {
        foreach (var z in LightZone.All)
            if (ZonaBasement(z) && Dalam(z, p)) return true;
        return false;
    }

    static string NamaZona(Vector2 p)
    {
        foreach (var z in LightZone.All)
            if (Dalam(z, p)) return z.zoneName;
        return "area gelap";
    }

    // Tidak ada collider (dinding, rak, perabot) dalam lingkaran r di sekitar titik p
    static bool Bebas(Vector2 p, float r)
    {
        foreach (var h in Physics2D.OverlapCircleAll(p, r))
        {
            if (h.isTrigger) continue;
            if (h.CompareTag("Player")) continue;
            if (h.GetComponentInParent<CustomerAI>() != null) continue;
            if (h.GetComponent<Door>() != null) continue;
            return false;
        }
        return true;
    }

    // Garis lurus a-b tidak tertahan collider apa pun
    static bool Lurus(Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float dist = d.magnitude;
        if (dist < 0.05f) return true;
        foreach (var h in Physics2D.CircleCastAll(a, 0.25f, d / dist, dist))
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.CompareTag("Player")) continue;
            if (h.collider.GetComponentInParent<CustomerAI>() != null) continue;
            if (h.collider.GetComponent<Door>() != null) continue;
            return false;
        }
        return true;
    }

    // Rute jalan dari a ke b lewat TileNav (daftar titik, dimulai dari a). null kalau tidak ada jalan.
    static List<Vector2> Jalur(Vector2 a, Vector2 b)
    {
        var hasil = new List<Vector2> { a };
        if (TileNav.Instance != null)
        {
            var p = TileNav.Instance.FindPath(a, b);
            if (p == null || p.Count == 0) return null;
            if (p.Count == 1 && !Lurus(a, p[0])) return null;    // TileNav gagal menemukan jalan
            hasil.AddRange(p);
            return hasil;
        }
        if (!Lurus(a, b)) return null;
        hasil.Add(b);
        return hasil;
    }

    // Titik-titik berjarak "jarak" sepanjang garis patah, dimulai dari titik pertama
    static List<Vector2> TitikSepanjang(List<Vector2> garis, float jarak, int jumlah)
    {
        var hasil = new List<Vector2> { garis[0] };
        float target = jarak;
        float tempuh = 0f;
        for (int i = 0; i < garis.Count - 1 && hasil.Count < jumlah; i++)
        {
            Vector2 a = garis[i], b = garis[i + 1];
            float seg = Vector2.Distance(a, b);
            if (seg < 0.001f) continue;
            while (tempuh + seg >= target && hasil.Count < jumlah)
            {
                hasil.Add(Vector2.Lerp(a, b, (target - tempuh) / seg));
                target += jarak;
            }
            tempuh += seg;
        }
        return hasil;
    }

    // Titik acak di lantai yang sama dengan pemain, jarak minD sampai maxD dari pemain.
    // cekJalan = true: titik harus punya ruang kosong dan bisa dijangkau pemain (bukan di dalam dinding atau ruang tertutup).
    bool PilihTitik(float minD, float maxD, bool cekJalan, out Vector2 p)
    {
        p = Vector2.zero;
        bool basement = DiBasement(player.position);
        var calon = new List<LightZone>();
        foreach (var z in LightZone.All)
            if (ZonaBasement(z) == basement) calon.Add(z);
        if (calon.Count == 0) return false;

        int cekRute = 0;
        for (int i = 0; i < 60; i++)
        {
            var z = calon[Random.Range(0, calon.Count)];
            Vector2 c = z.transform.position;
            Vector2 q = c + new Vector2(Random.Range(-0.5f, 0.5f) * z.size.x, Random.Range(-0.5f, 0.5f) * z.size.y);
            float d = Vector2.Distance(q, player.position);
            if (d < minD || d > maxD) continue;
            if (!Bebas(q, cekJalan ? 0.45f : 0.3f)) continue;

            if (cekJalan)
            {
                if (cekRute >= 6) break;               // batasi pencarian rute supaya tidak berat
                cekRute++;
                if (Jalur(player.position, q) == null) continue;
            }
            p = q;
            return true;
        }
        return false;
    }

    // ================= Gambar bawaan =================

    void UpdateKedipan()
    {
        for (int i = kedipan.Count - 1; i >= 0; i--)
        {
            var k = kedipan[i];
            if (k.sr == null) { kedipan.RemoveAt(i); continue; }
            if (k.umur > 0f)
            {
                k.umur -= Time.deltaTime;
                if (k.umur <= 0f) { kedipan.RemoveAt(i); continue; }
            }
            var c = k.sr.color;
            c.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
            k.sr.color = c;
        }
    }

    static Sprite Titik()
    {
        if (sTitik != null) return sTitik;
        const int N = 16;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float c = (N - 1) / 2f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / (N * 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1.4f - d * 1.4f)));
            }
        tex.Apply();
        sTitik = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 32f);
        return sTitik;
    }

    // Telapak kaki basah (oval gelap kebiruan agak transparan)
    static Sprite Jejak()
    {
        if (sJejak != null) return sJejak;
        const int W = 10, H = 18;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float cx = (W - 1) / 2f, cy = (H - 1) / 2f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x - cx) / (W * 0.5f);
                float dy = (y - cy) / (H * 0.5f);
                float d = dx * dx + dy * dy;
                float a = d <= 1f ? Mathf.Clamp01((1f - d) * 3f) * 0.8f : 0f;
                tex.SetPixel(x, y, new Color(0.06f, 0.11f, 0.16f, a));
            }
        tex.Apply();
        sJejak = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 32f);
        return sJejak;
    }
}