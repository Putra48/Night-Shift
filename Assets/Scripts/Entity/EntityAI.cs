using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Entity: FSM Dormant - Presence - Stalk - Hunt - Retreat (GDD Mechanic 4), pathfinding lewat TileNav.
// Dibuat otomatis tiap kali scene level dimuat (punya ShiftClock dan LightZone).
// Sprite animasi: Resources/Entity/{Presence,Stalk,Hunt,Retreat}_0,_1,_2,_3
//
// - Banyak entity: Level 1 = 1, Level 2 = 2, Level 3 = 3, semua aktif sejak awal (atur di "faseMulai" di bawah).
//   Tiap entity punya state sendiri. Yang dipakai bersama: meter kehadiran, jeda suara, jeda kontak.
// - Jumlah pemburu: diundi acak tiap "gelombang" Hunt (1, 2, atau 3 entity), peluangnya naik mengikuti fase
//   (lihat UndiBatasHunt). Gelombang baru dimulai saat entity masuk Hunt dan tidak ada entity lain yang berburu.
// - Level 3: dua lantai (toko dan basement). Entity hanya berpindah dalam lantainya. Kalau pemain naik/turun
//   tangga dan lantainya beda lebih dari "Jeda Beda Lantai", entity kehilangan jejak (Hunt -> Retreat, lainnya -> Dormant)
//   lalu muncul lagi di lantai pemain.
// - Level 3: entity pertama aktif sejak awal malam (setelah "Jeda Awal Level 3").
// - Suara:
//     muncul  -> sfx_entity_muncul
//     Stalk   -> sfx_entity_muncul
//     Hunt    -> sfx_entity_stalk
//     kontak  -> jumpscare (JumpscareOverlay: gambar + sfx_jumpscare)
// - Tombol ` (backquote, di kiri angka 1) saat Play: tampilkan label state dan panel info entity.
public class EntityAI : MonoBehaviour
{
    public enum State { Dormant, Presence, Stalk, Hunt, Retreat }
    public enum Cap { Auto, Presence, Stalk, Hunt }

    public static EntityAI Instance { get; private set; }          // entity pertama
    public static readonly List<EntityAI> Semua = new List<EntityAI>();
    public State Current { get; private set; }

    // R07: kehadiran entity 0-100, naik +25 saat fenomena nyata diperiksa (dipakai bersama semua entity)
    public static float PresenceMeter;
    public static void AddPresence(float v) { PresenceMeter = Mathf.Clamp(PresenceMeter + v, 0f, 100f); }

    // ================= Jumlah dan jadwal entity (ubah di sini) =================

    // Satu baris per level (Level 1, 2, 3). Isi baris = fase mulai aktif tiap entity.
    // Fase: 0 NORMAL, 1 SUSPICIOUS, 2 DANGEROUS, 3 CRITICAL, 4 FINAL.
    // Jumlah angka di satu baris = jumlah entity di level itu.
    static readonly int[][] faseMulai =
    {
        new[] { 0 },            // Level 1: 1 entity
        new[] { 0, 0 },         // Level 2: 2 entity sejak awal
        new[] { 0, 0, 0 }       // Level 3: 3 entity sejak awal
    };

    [Header("Info (hanya baca)")]
    [SerializeField] int debugNomor;
    [SerializeField] State debugState;
    [SerializeField] float debugStateTime;
    [SerializeField] float debugPresenceMeter;
    [SerializeField] int debugLantaiEntity;
    [SerializeField] int debugLantaiPemain;

    [Header("Animasi (frame per detik)")]
    public float presenceFps = 4f;
    public float stalkFps = 5f;
    public float huntFps = 10f;
    public float retreatFps = 6f;

    [Header("Kecepatan (unit/detik) - parameter tuning")]
    public float presenceSpeed = 1.0f;
    public float stalkSpeed = 1.9f;
    public float huntSpeed = 4.0f;
    public float survivalSpeedMul = 1.15f;
    public float lightSlow = 0.5f;

    [Header("Aturan (GDD)")]
    public float stalkRange = 8f;
    public float stalkKeep = 2.5f;
    public float presenceRing = 5f;
    public float noiseRadius = 8f;
    public float contactDistance = 0.7f;
    public int contactDamage = 50;
    public float playerStun = 1f;
    public float stunAfterBreaker = 3f;
    public float checkHideSeconds = 5f;
    public float sawHideDistance = 6f;
    public float beamRetreatTime = 1.2f;
    public float huntBeamRetreatTime = 2.5f;

    [Header("Banyak entity")]
    public float jedaAntarEntity = 8f;      // entity ke-2 dan ke-3 muncul setidaknya sekian detik lebih lambat dari yang sebelumnya
    public float jarakAntarEntity = 6f;     // jarak minimal saat muncul dari entity lain
    public float jedaKontak = 2.5f;         // setelah satu entity menyentuh pemain, entity lain tidak bisa menyentuh selama ini

    [Header("Level 3 (dua lantai)")]
    public float jedaAwalLevel3 = 15f;      // detik sebelum entity pertama muncul di Level 3
    public float jedaBedaLantai = 3f;       // detik sebelum entity kehilangan jejak setelah pemain pindah lantai

    [Header("Kehadiran (R07)")]
    public float presenceDecay = 1.5f;      // meter turun per detik
    public float presenceMinRing = 3f;      // jarak berkeliaran saat meter 100

    [Header("Suara")]
    public bool suaraAktif = true;
    public bool teksSuara = true;           // takarir singkat saat Stalk dan Hunt (aksesibilitas)
    public float jarakSuaraMax = 16f;       // makin jauh dari pemain, makin pelan (minimum 30%)
    public float cooldownMuncul = 25f;      // sfx_entity_muncul saat entity baru muncul
    public float cooldownStalk = 20f;       // sfx_entity_muncul saat masuk Stalk
    public float cooldownStinger = 12f;     // sfx_entity_stalk saat masuk Hunt

    [Header("Aset Sprite (opsional: kosong = pakai Resources/Entity)")]
    public Sprite presenceSprite;
    public Sprite stalkSprite;
    public Sprite huntSprite;
    public Sprite retreatSprite;
    public float spriteScale = 1f;
    public bool aboveDarkness = true;

    [Header("Tampilan")]
    public bool drawEyes = true;
    public bool showStateLabel = false;     // tombol ` (backquote) saat Play

    [Header("Tes cepat (saat Play)")]
    public Cap debugCap = Cap.Auto;
    public bool demoHotkeys = true;         // F6 Presence, F7 Stalk, F8 Hunt, F9 Retreat, Home = kembali Auto (hanya entity pertama)

    Transform player;
    PlayerController pc;
    Camera cam;

    SpriteRenderer body, eyeL, eyeR;
    TextMeshPro label;
    Sprite sPresence, sStalk, sHunt, sRetreat;
    Sprite[] fPresence, fStalk, fHunt, fRetreat;
    float animTimer;
    bool movedNow;
    float alpha, eyesA, blinkTimer = 2f;
    bool blinkOff;

    float stateTime, beamTime, waypointTimer, stuck, dormantDelay = 1f;
    float retreatLeft, stunTimer, checkTimer, repathTimer;
    float bedaLantai;
    bool pendingRetreat, sawHide, prevHidden;
    Vector2 waypoint, retreatTarget, lastTarget;
    List<Vector2> path;
    int pathIndex;
    readonly Dictionary<LightZone, LightZone.State> zoneState = new Dictionary<LightZone, LightZone.State>();

    // Dipakai bersama semua entity
    static int nomorBerikut;
    static float cdMuncul, cdStalk, cdStinger;   // jeda suara, supaya beberapa entity tidak membunyikan suara yang sama bersamaan
    static float kontakBukaLagi;                 // waktu paling cepat entity berikutnya boleh menyentuh pemain
    static int batasGelombang = 1;               // jumlah pemburu pada gelombang Hunt yang sedang berjalan (diundi acak)
    int nomor;                                   // 0 = entity pertama

    // Level diambil dari nama scene (Level3_Survival -> 3), supaya tetap benar walau scene dimainkan langsung dari editor
    static int levelAktif = 1;
    static int Level { get { return levelAktif; } }
    float Mul { get { return GameSession.Mode == "Survival" ? survivalSpeedMul : 1f; } }

    static int HitungLevel()
    {
        string n = SceneManager.GetActiveScene().name;
        if (n.Length > 5 && n.StartsWith("Level") && char.IsDigit(n[5])) return n[5] - '0';
        return GameSession.Level;
    }

    // ================= Jumlah dan jadwal =================

    static int IndeksLevel() { return Mathf.Clamp(Level, 1, 3) - 1; }
    static int JumlahEntity() { return faseMulai[IndeksLevel()].Length; }

    // Fase paling awal entity ini boleh aktif
    int FaseMulai()
    {
        var a = faseMulai[IndeksLevel()];
        return nomor < a.Length ? a[nomor] : 0;
    }

    static int FaseIndeks(string ph)
    {
        switch (ph)
        {
            case "NORMAL":     return 0;
            case "SUSPICIOUS": return 1;
            case "DANGEROUS":  return 2;
            case "CRITICAL":   return 3;
            default:           return 4;
        }
    }

    // ================= Gelombang Hunt (jumlah pemburu acak) =================

    // Masih ada tempat untuk satu entity lagi yang berburu pada gelombang ini?
    bool SlotHuntBebas()
    {
        if (debugCap == Cap.Hunt) return true;       // tes manual tidak dibatasi
        int n = 0;
        foreach (var e in Semua)
            if (e != null && e != this && e.Current == State.Hunt) n++;
        if (n == 0) return true;                      // gelombang baru: selalu boleh, batasnya diundi di Enter()
        return n < batasGelombang;
    }

    bool AdaEntityLainBerburu()
    {
        foreach (var e in Semua)
            if (e != null && e != this && e.Current == State.Hunt) return true;
        return false;
    }

    // Undi jumlah pemburu untuk satu gelombang: 1, 2, atau 3. Peluangnya naik mengikuti fase.
    static int UndiBatasHunt()
    {
        int maks = JumlahEntity();
        if (maks <= 1) return 1;

        string ph = ShiftClock.I != null ? ShiftClock.I.Phase : "NORMAL";
        bool survival = GameSession.Mode == "Survival";

        // peluang (%) untuk 1 dan 2 pemburu; sisanya = 3 pemburu
        int p1, p2;
        switch (ph)
        {
            case "CRITICAL": p1 = 50; p2 = 35; break;   // 15% tiga
            case "FINAL":    p1 = 25; p2 = 40; break;   // 35% tiga
            default:         p1 = 80; p2 = 20; break;   // Dangerous / Disturbance tinggi: jarang lebih dari satu
        }
        if (!survival) { p1 = 80; p2 = 20; }            // Ekonomi: paling banyak 2

        int r = Random.Range(0, 100);
        int n = r < p1 ? 1 : (r < p1 + p2 ? 2 : 3);

        if (PlayerVitals.Health <= 50f) n = Mathf.Min(n, 2);   // HP tinggal satu sentuhan: jangan dikeroyok tiga
        return Mathf.Clamp(n, 1, maks);
    }

    bool DekatEntityLain(Vector2 p, float jarak)
    {
        foreach (var e in Semua)
        {
            if (e == null || e == this || e.Current == State.Dormant) continue;
            if (Vector2.Distance(e.transform.position, p) < jarak) return true;
        }
        return false;
    }

    static bool KontakBoleh() { return Time.time >= kontakBukaLagi; }

    // ================= Lantai (toko / basement) =================

    static readonly List<Rect> areaBasement = new List<Rect>();

    static bool ZonaBasement(LightZone z)
    {
        string a = (z.zoneName ?? "").ToLower();
        string b = z.name.ToLower();
        return a.Contains("bawah") || a.Contains("basement") || b.Contains("bawah") || b.Contains("basement");
    }

    static void BangunLantai()
    {
        areaBasement.Clear();
        foreach (var z in LightZone.All)
        {
            if (!ZonaBasement(z)) continue;
            Vector2 c = z.transform.position;
            areaBasement.Add(new Rect(c.x - z.size.x * 0.5f - 1.5f, c.y - z.size.y * 0.5f - 1.5f,
                                      z.size.x + 3f, z.size.y + 3f));
        }
    }

    // 0 = lantai toko (dan semua level tanpa basement), 1 = basement
    static int Lantai(Vector2 p)
    {
        for (int i = 0; i < areaBasement.Count; i++)
            if (areaBasement[i].Contains(p)) return 1;
        return 0;
    }

    static int LantaiZona(LightZone z) { return ZonaBasement(z) ? 1 : 0; }

    // ================= Pembuatan otomatis =================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySpawn();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TrySpawn();
    }

    // Dipanggil tiap kali scene baru dimuat: buat Entity kalau scene itu level (punya ShiftClock dan LightZone).
    // Jumlahnya mengikuti level (lihat faseMulai).
    static void TrySpawn()
    {
        if (FindFirstObjectByType<ShiftClock>() == null) return;
        if (FindFirstObjectByType<LightZone>() == null) return;
        if (FindFirstObjectByType<EntityAI>() != null) return;

        Semua.Clear();
        levelAktif = HitungLevel();
        int n = JumlahEntity();
        for (int i = 0; i < n; i++)
        {
            nomorBerikut = i;
            new GameObject(n > 1 ? "Entity " + (i + 1) : "Entity").AddComponent<EntityAI>();
        }
    }

    void Awake()
    {
        nomor = nomorBerikut;
        debugNomor = nomor + 1;
        levelAktif = HitungLevel();
        Semua.Add(this);
        Current = State.Dormant;

        if (nomor == 0)
        {
            Instance = this;
            PresenceMeter = 0f;
            cdMuncul = cdStalk = cdStinger = 0f;
            kontakBukaLagi = 0f;
            batasGelombang = 1;
        }

        dormantDelay = (Level >= 3 ? jedaAwalLevel3 : 1f) + nomor * jedaAntarEntity;
        BuildVisual();
    }

    void OnDestroy()
    {
        Semua.Remove(this);
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; pc = p.GetComponent<PlayerController>(); }
        cam = Camera.main;
        BangunLantai();
    }

    // ================= Update utama =================

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.backquoteKey.wasPressedThisFrame) showStateLabel = !showStateLabel;

        // Tombol tes hanya mengendalikan entity pertama
        if (demoHotkeys && nomor == 0 && kb != null)
        {
            if (kb.f6Key.wasPressedThisFrame) ForceState(State.Presence, Cap.Presence);
            if (kb.f7Key.wasPressedThisFrame) ForceState(State.Stalk, Cap.Stalk);
            if (kb.f8Key.wasPressedThisFrame) ForceState(State.Hunt, Cap.Hunt);
            if (kb.f9Key.wasPressedThisFrame) ForceState(State.Retreat, Cap.Hunt);
            if (kb.homeKey.wasPressedThisFrame) debugCap = Cap.Auto;
        }

        debugState = Current;
        debugStateTime = stateTime;
        movedNow = false;

        // Meter dan jeda suara dihitung sekali per frame (oleh entity pertama), bukan sekali per entity
        float dt0 = Time.deltaTime;
        if (nomor == 0)
        {
            cdMuncul -= dt0; cdStalk -= dt0; cdStinger -= dt0;
            PresenceMeter = Mathf.Max(0f, PresenceMeter - presenceDecay * dt0);
        }
        debugPresenceMeter = PresenceMeter;

        var clock = ShiftClock.I;
        if (player == null || clock == null || clock.Finished || ShiftResult.Ended) return;

        float dt = Time.deltaTime;
        stateTime += dt;

        debugLantaiEntity = Lantai(transform.position);
        debugLantaiPemain = Lantai(player.position);

        TrackZones();
        TrackHide();

        if (stunTimer > 0f)
        {
            stunTimer -= dt;
            if (stunTimer <= 0f && pendingRetreat) { pendingRetreat = false; EnterRetreat(); }
            Visual();
            return;
        }

        // Pemain di lantai lain: entity diam dulu, lalu kehilangan jejak
        if (Current != State.Dormant && Current != State.Retreat &&
            Lantai(transform.position) != Lantai(player.position))
        {
            bedaLantai += dt;
            if (bedaLantai >= jedaBedaLantai)
            {
                bedaLantai = 0f;
                if (Current == State.Hunt) EnterRetreat();
                else GoDormant(Random.Range(2f, 4f));
            }
            Visual();
            return;
        }
        bedaLantai = 0f;

        State cap = MaxAllowed();
        switch (Current)
        {
            case State.Dormant:  UpdateDormant(cap); break;
            case State.Presence: UpdatePresence(cap); break;
            case State.Stalk:    UpdateStalk(cap); break;
            case State.Hunt:     UpdateHunt(cap); break;
            case State.Retreat:  UpdateRetreat(); break;
        }
        Visual();
    }

    // State tertinggi yang boleh dicapai sekarang (level + fase + Disturbance), sesuai GDD
    State MaxAllowed()
    {
        if (debugCap == Cap.Presence) return State.Presence;
        if (debugCap == Cap.Stalk) return State.Stalk;
        if (debugCap == Cap.Hunt) return State.Hunt;

        string ph = ShiftClock.I.Phase;

        // Entity tambahan belum waktunya aktif
        if (FaseIndeks(ph) < FaseMulai()) return State.Dormant;

        State s;
        switch (ph)
        {
            case "NORMAL":     s = Level >= 2 ? State.Presence : State.Dormant; break;
            case "SUSPICIOUS": s = State.Presence; break;
            case "DANGEROUS":  s = State.Stalk; break;
            default:           s = State.Hunt; break;
        }
        if (Level >= 2 && PlayerVitals.Disturbance >= 75f) s = State.Hunt;
        if (Level == 1 && s > State.Presence) s = State.Presence;   // GDD: Level 1 hanya sampai Presence
        return s;
    }

    // ================= State: Dormant =================

    void UpdateDormant(State cap)
    {
        if (cap < State.Presence) return;
        // R07: makin tinggi kehadiran, makin cepat entity muncul
        dormantDelay -= Time.deltaTime * (1f + PresenceMeter / 25f);
        if (dormantDelay > 0f) return;
        if (!HasDark() && Level < 3) return;

        Vector2 p;
        if (!PickSpawn(out p)) return;
        transform.position = p;
        alpha = 0f; eyesA = 0f;
        Enter(State.Presence);
        MainkanMuncul();
    }

    // ================= State: Presence =================

    void UpdatePresence(State cap)
    {
        if (cap < State.Presence) { GoDormant(2f); return; }
        if (!HasDark() && Level < 3) { GoDormant(2f); return; }

        if (InBeam(transform.position)) beamTime += Time.deltaTime;
        else beamTime = Mathf.Max(0f, beamTime - Time.deltaTime);
        if (beamTime >= beamRetreatTime) { EnterRetreat(); return; }

        waypointTimer -= Time.deltaTime;
        if (waypointTimer <= 0f || Vector2.Distance(transform.position, waypoint) < 0.4f)
        {
            waypoint = PickWaypoint();
            waypointTimer = Random.Range(3f, 6f);
        }

        bool moved = Follow(waypoint, presenceSpeed * Mul, true);
        stuck = moved ? 0f : stuck + Time.deltaTime;
        if (stuck > 1.5f) { waypointTimer = 0f; stuck = 0f; }

        if (cap >= State.Stalk && stateTime > 10f &&
            Vector2.Distance(transform.position, player.position) < stalkRange)
            Enter(State.Stalk);
    }

    // ================= State: Stalk =================

    void UpdateStalk(State cap)
    {
        if (cap < State.Stalk) { Enter(State.Presence); return; }

        Vector2 pos = transform.position;
        Vector2 pp = player.position;
        float dist = Vector2.Distance(pos, pp);
        if (dist > stalkRange * 1.6f) { Enter(State.Presence); return; }

        if (InBeam(pos)) beamTime += Time.deltaTime;
        else beamTime = Mathf.Max(0f, beamTime - Time.deltaTime);
        if (beamTime >= beamRetreatTime) { EnterRetreat(); return; }

        string ph = ShiftClock.I.Phase;
        bool critical = ph == "CRITICAL" || ph == "FINAL";
        bool noisy = pc != null && pc.Sprinting && dist < noiseRadius && !IsLit(pp);
        if (cap >= State.Hunt && SlotHuntBebas() &&
            (noisy || PlayerVitals.Disturbance >= 75f || (critical && stateTime > 6f)))
        {
            Enter(State.Hunt);
            return;
        }

        if (dist > stalkKeep + 0.3f)
        {
            Vector2 toPlayer = (pp - pos).normalized;
            Follow(pp - toPlayer * stalkKeep, stalkSpeed * Mul, true);
        }
    }

    // ================= State: Hunt =================

    void UpdateHunt(State cap)
    {
        Vector2 pos = transform.position;
        Vector2 pp = player.position;
        float dist = Vector2.Distance(pos, pp);

        if (InBeam(pos)) beamTime += Time.deltaTime;
        else beamTime = Mathf.Max(0f, beamTime - Time.deltaTime);
        if (beamTime >= huntBeamRetreatTime) { EnterRetreat(); return; }

        if (stateTime > 15f && cap < State.Hunt) { Enter(State.Stalk); return; }

        if (PlayerHide.IsHidden)
        {
            Follow(pp, huntSpeed * Mul, false);
            if (dist < 1.2f)
            {
                if (sawHide) { PullOut(); return; }
                checkTimer += Time.deltaTime;
                if (checkTimer >= checkHideSeconds) EnterRetreat();
            }
            return;
        }

        checkTimer = 0f;
        Follow(pp, huntSpeed * Mul, false);
        if (dist < contactDistance) Contact();
    }

    // ================= State: Retreat =================

    void UpdateRetreat()
    {
        retreatLeft -= Time.deltaTime;
        Follow(retreatTarget, stalkSpeed * Mul, false);
        if (retreatLeft <= 0f) GoDormant(Level >= 2 && ShiftClock.I.Phase == "FINAL" ? 3f : Random.Range(6f, 10f));
    }

    float RetreatDuration()
    {
        if (ShiftClock.I != null && ShiftClock.I.Phase == "FINAL") return 5f;
        return GameSession.Mode == "Survival" ? Random.Range(7f, 10f) : Random.Range(10f, 12f);
    }

    // ================= Transisi =================

    void Enter(State s)
    {
        State sebelum = Current;
        Current = s;
        stateTime = 0f;
        beamTime = 0f;
        waypointTimer = 0f;
        checkTimer = 0f;
        stuck = 0f;
        path = null;

        if (s == State.Stalk && sebelum != State.Stalk) MainkanStalk();
        if (s == State.Hunt && sebelum != State.Hunt)
        {
            // gelombang baru (belum ada entity lain yang berburu): undi jumlah pemburu
            if (!AdaEntityLainBerburu()) batasGelombang = UndiBatasHunt();
            MainkanHunt();
        }
    }

    void GoDormant(float delay)
    {
        Enter(State.Dormant);
        dormantDelay = delay;
    }

    void EnterRetreat()
    {
        Enter(State.Retreat);
        retreatLeft = RetreatDuration();
        retreatTarget = PickFarPoint();
    }

    void Contact()
    {
        // Entity lain baru saja menyentuh pemain: jangan menumpuk serangan saat jumpscare atau stun masih berjalan
        if (!KontakBoleh()) return;

        bool mematikan = PlayerVitals.Health - contactDamage <= 0f;
        bool tampil = suaraAktif && JumpscareOverlay.Mainkan();   // jumpscare dulu

        if (mematikan && tampil)
        {
            // Serangan terakhir: tahan kematian sampai jumpscare selesai, baru layar hasil muncul
            kontakBukaLagi = Time.time + JumpscareOverlay.Durasi + 3f;
            stunTimer = JumpscareOverlay.Durasi + 1f;
            if (pc != null) pc.InputLocked = true;
            StartCoroutine(KontakMematikan());
            return;
        }

        kontakBukaLagi = Time.time + jedaKontak;
        TerapkanKontak();
        if (pc != null) StartCoroutine(StunPlayer());
        EnterRetreat();
    }

    IEnumerator KontakMematikan()
    {
        yield return new WaitForSecondsRealtime(JumpscareOverlay.Durasi);
        stunTimer = 0f;
        TerapkanKontak();      // HP jadi 0 -> layar hasil muncul
        EnterRetreat();
    }

    void TerapkanKontak()
    {
        PlayerVitals.Health = Mathf.Max(0f, PlayerVitals.Health - contactDamage);
        DamageFlash.Show();
        NightHUD.Say("Ada yang menyentuhmu!  HP -" + contactDamage, 3f);
    }

    void PullOut()
    {
        if (!KontakBoleh()) return;
        var h = player.GetComponent<PlayerHide>();
        if (h != null) h.Exit();
        Contact();
    }

    IEnumerator StunPlayer()
    {
        pc.InputLocked = true;
        yield return new WaitForSeconds(playerStun);
        if (!PlayerHide.IsHidden) pc.InputLocked = false;
    }

    // ================= Suara =================

    void Suara(string nama, float vol)
    {
        if (!suaraAktif) return;
        AudioManager.Efek(nama, Mathf.Clamp01(vol));
    }

    // 1 saat dekat, turun sampai 0.3 di jarak jarakSuaraMax
    float VolJarak()
    {
        if (player == null) return 1f;
        float d = Vector2.Distance(transform.position, player.position);
        return Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(d / Mathf.Max(1f, jarakSuaraMax)));
    }

    // Entity baru muncul
    void MainkanMuncul()
    {
        if (cdMuncul > 0f) return;
        cdMuncul = cooldownMuncul;
        Suara("sfx_entity_muncul", 0.8f * VolJarak());
    }

    // Stalk memakai suara yang sama dengan muncul
    void MainkanStalk()
    {
        if (cdStalk > 0f) return;
        cdStalk = cooldownStalk;
        Suara("sfx_entity_muncul", VolJarak());
        if (teksSuara) NightHUD.Say("[ langkah pelan di dekatmu ]", 2.5f);
    }

    // Hunt: entity langsung menyerang, memakai sfx_entity_stalk
    void MainkanHunt()
    {
        if (cdStinger > 0f) return;
        cdStinger = cooldownStinger;
        Suara("sfx_entity_stalk", 1f);
        if (teksSuara) NightHUD.Say("[ sesuatu berlari ke arahmu! ]", 2.5f);
    }

    // Kontak = serangan kena pemain: jumpscare (gambar 0,8 detik + suara sfx_jumpscare)
    void MainkanKontak()
    {
        if (!suaraAktif) return;
        JumpscareOverlay.Mainkan();
    }

    // ================= Deteksi kejadian =================

    void TrackZones()
    {
        foreach (var z in LightZone.All)
        {
            LightZone.State prev;
            if (!zoneState.TryGetValue(z, out prev)) prev = z.Current;

            if (prev != LightZone.State.On && z.Current == LightZone.State.On &&
                Current != State.Dormant && Current != State.Retreat &&
                Inside(z, transform.position))
            {
                stunTimer = stunAfterBreaker;
                pendingRetreat = true;
                NightHUD.Say("Lampu menyala. Sesuatu mundur dari cahaya...", 3f);
            }
            zoneState[z] = z.Current;
        }
    }

    void TrackHide()
    {
        bool hidden = PlayerHide.IsHidden;
        if (hidden && !prevHidden)
            sawHide = (Current == State.Hunt || Current == State.Stalk) &&
                      Vector2.Distance(transform.position, player.position) <= sawHideDistance;
        if (!hidden) sawHide = false;
        prevHidden = hidden;
    }

    // ================= Cahaya dan zona =================

    static bool Inside(LightZone z, Vector2 p)
    {
        Vector2 c = z.transform.position;
        return Mathf.Abs(p.x - c.x) <= z.size.x * 0.5f && Mathf.Abs(p.y - c.y) <= z.size.y * 0.5f;
    }

    static bool IsLit(Vector2 p)
    {
        if (FinalBlackout.Aktif) return false;   // blackout fase Final: seluruh map gelap
        foreach (var z in LightZone.All)
            if (Inside(z, p)) return z.Current == LightZone.State.On;
        return true;
    }

    static bool HasDark()
    {
        foreach (var z in LightZone.All) if (z.Current != LightZone.State.On) return true;
        return false;
    }

    // lantai: 0 toko, 1 basement, -1 semua lantai
    static LightZone RandomDarkZone(int lantai)
    {
        var list = new List<LightZone>();
        foreach (var z in LightZone.All)
            if (z.Current != LightZone.State.On && (lantai < 0 || LantaiZona(z) == lantai)) list.Add(z);
        if (list.Count == 0 && Level >= 3)
            foreach (var z in LightZone.All)
                if (lantai < 0 || LantaiZona(z) == lantai) list.Add(z);
        return list.Count == 0 ? null : list[Random.Range(0, list.Count)];
    }

    static LightZone DarkZoneContaining(Vector2 p)
    {
        foreach (var z in LightZone.All)
            if (z.Current != LightZone.State.On && Inside(z, p)) return z;
        return null;
    }

    static Vector2 RandomIn(LightZone z)
    {
        Vector2 c = z.transform.position;
        return c + new Vector2(Random.Range(-0.5f, 0.5f) * z.size.x, Random.Range(-0.5f, 0.5f) * z.size.y);
    }

    static bool IsFree(Vector2 p)
    {
        foreach (var h in Physics2D.OverlapCircleAll(p, 0.3f))
        {
            if (h.isTrigger) continue;
            if (h.CompareTag("Player")) continue;
            if (h.GetComponentInParent<CustomerAI>() != null) continue;
            return false;
        }
        return true;
    }

    bool InBeam(Vector2 p)
    {
        if (!PlayerVitals.FlashlightOn || PlayerVitals.Battery <= 0f || PlayerHide.IsHidden) return false;
        Vector2 origin = (Vector2)player.position + new Vector2(0f, 0.6f);
        Vector2 to = p + new Vector2(0f, 0.8f) - origin;
        float d = to.magnitude;
        if (d > 4f) return false;
        if (d < 0.01f) return true;
        return Vector2.Angle(AimDir(origin), to) <= 45f;
    }

    Vector2 AimDir(Vector2 origin)
    {
        if (cam == null) cam = Camera.main;
        var m = Mouse.current;
        if (cam == null || m == null) return Vector2.up;
        Vector2 sp = m.position.ReadValue();
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
        Vector2 d = (Vector2)w - origin;
        return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.up;
    }

    // ================= Titik tujuan =================

    // Muncul di lantai tempat pemain berada, jauh dari pemain dan dari entity lain
    bool PickSpawn(out Vector2 p)
    {
        p = Vector2.zero;
        var zone = RandomDarkZone(Lantai(player.position));
        if (zone == null) return false;
        for (int i = 0; i < 25; i++)
        {
            Vector2 c = RandomIn(zone);
            if (!IsFree(c)) continue;
            if (i < 20 && Vector2.Distance(c, player.position) < 6f) continue;
            if (i < 20 && DekatEntityLain(c, jarakAntarEntity)) continue;
            p = c;
            return true;
        }
        return false;
    }

    // Berkeliaran di zona gelap lantainya, condong ke jarak "ring" dari pemain.
    // R07: makin tinggi kehadiran, ring makin kecil (entity makin dekat).
    Vector2 PickWaypoint()
    {
        var zone = DarkZoneContaining(transform.position);
        if (zone == null) zone = RandomDarkZone(Lantai(transform.position));
        if (zone == null) return transform.position;

        Vector2 best = transform.position;
        float bestScore = float.MaxValue;
        float ring = Mathf.Lerp(presenceRing, presenceMinRing, PresenceMeter / 100f);
        for (int i = 0; i < 10; i++)
        {
            Vector2 p = RandomIn(zone);
            if (!IsFree(p)) continue;
            if (DekatEntityLain(p, 3f)) continue;     // jangan menumpuk dengan entity lain
            float score = Mathf.Abs(Vector2.Distance(p, player.position) - ring);
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    // Mundur ke titik terjauh dari pemain, tetap di lantai entity
    Vector2 PickFarPoint()
    {
        Vector2 best = transform.position;
        float bestDist = -1f;
        int lantaiSaya = Lantai(transform.position);
        for (int i = 0; i < 14; i++)
        {
            if (LightZone.All.Count == 0) break;
            LightZone z = LightZone.All[Random.Range(0, LightZone.All.Count)];
            if (z == null) break;
            if (LantaiZona(z) != lantaiSaya) continue;
            Vector2 p = RandomIn(z);
            if (!IsFree(p)) continue;
            float d = Vector2.Distance(p, player.position);
            if (d > bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    // ================= Gerak =================

    bool Follow(Vector2 target, float speed, bool avoidLit)
    {
        repathTimer -= Time.deltaTime;
        if (path == null || repathTimer <= 0f || (target - lastTarget).sqrMagnitude > 4f)
        {
            repathTimer = 0.5f;
            lastTarget = target;
            BuildPath(target);
        }

        Vector2 pos = transform.position;
        Vector2 wp = target;
        if (path != null && pathIndex < path.Count)
        {
            wp = path[pathIndex];
            if (Vector2.Distance(pos, wp) < 0.15f) { pathIndex++; return true; }
        }
        return Step(wp, speed, avoidLit);
    }

    void BuildPath(Vector2 target)
    {
        path = null;
        pathIndex = 0;
        if (TileNav.Instance == null) return;
        path = TileNav.Instance.FindPath(transform.position, target);
        if (path != null && path.Count == 0) path = null;
    }

    bool Step(Vector2 wp, float speed, bool avoidLit)
    {
        Vector2 pos = transform.position;
        if (avoidLit && IsLit(wp) && !IsLit(pos)) return false;

        float sp = speed;
        if (IsLit(pos) || InBeam(pos)) sp *= lightSlow;

        Vector2 next = Vector2.MoveTowards(pos, wp, sp * Time.deltaTime);
        Vector2 d = next - pos;
        if (Mathf.Abs(d.x) > 0.0001f) body.flipX = d.x < 0f;
        transform.position = next;
        if (d.sqrMagnitude > 0.000001f) movedNow = true;
        return true;
    }

    // ================= Tampilan =================

    // Muat Resources/Entity/{nama}_0, _1, _2, ... ; kalau tidak ada, pakai satu sprite biasa
    static Sprite[] LoadFrames(string name, Sprite single)
    {
        var list = new List<Sprite>();
        for (int i = 0; i < 16; i++)
        {
            var s = Resources.Load<Sprite>("Entity/" + name + "_" + i);
            if (s == null) break;
            list.Add(s);
        }
        if (list.Count == 0) list.Add(single);
        return list.ToArray();
    }

    void BuildVisual()
    {
        sPresence = presenceSprite != null ? presenceSprite : Resources.Load<Sprite>("Entity/Presence");
        sStalk    = stalkSprite    != null ? stalkSprite    : Resources.Load<Sprite>("Entity/Stalk");
        sHunt     = huntSprite     != null ? huntSprite     : Resources.Load<Sprite>("Entity/Hunt");
        sRetreat  = retreatSprite  != null ? retreatSprite  : Resources.Load<Sprite>("Entity/Retreat");

        if (sPresence == null) sPresence = Resources.Load<Sprite>("Entity/Presence_0");
        if (sStalk == null)    sStalk    = Resources.Load<Sprite>("Entity/Stalk_0");
        if (sHunt == null)     sHunt     = Resources.Load<Sprite>("Entity/Hunt_0");
        if (sRetreat == null)  sRetreat  = Resources.Load<Sprite>("Entity/Retreat_0");

        Sprite any = null;
        if (sPresence != null) any = sPresence;
        else if (sStalk != null) any = sStalk;
        else if (sHunt != null) any = sHunt;
        else if (sRetreat != null) any = sRetreat;

        Sprite fallback = any != null ? any : MakeBody();
        if (sPresence == null) sPresence = fallback;
        if (sStalk == null) sStalk = fallback;
        if (sHunt == null) sHunt = fallback;
        if (sRetreat == null) sRetreat = fallback;
        if (any != null) drawEyes = false;   // gambar asli sudah punya mata

        fPresence = LoadFrames("Presence", sPresence);
        fStalk    = LoadFrames("Stalk", sStalk);
        fHunt     = LoadFrames("Hunt", sHunt);
        fRetreat  = LoadFrames("Retreat", sRetreat);

        var bgo = new GameObject("Badan");
        bgo.transform.SetParent(transform, false);
        body = bgo.AddComponent<SpriteRenderer>();
        body.sprite = sPresence;
        body.color = new Color(1f, 1f, 1f, 0f);

        Sprite eye = MakeEye();
        eyeL = MakeEyeRenderer("MataKiri", eye, -0.17f);
        eyeR = MakeEyeRenderer("MataKanan", eye, 0.17f);

        var lgo = new GameObject("Label");
        lgo.transform.SetParent(transform, false);
        lgo.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        label = lgo.AddComponent<TextMeshPro>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 3f;
        label.color = new Color(1f, 0.45f, 0.45f);
        label.sortingOrder = 4600;
        label.rectTransform.sizeDelta = new Vector2(6f, 1f);
        label.text = "";
    }

    SpriteRenderer MakeEyeRenderer(string name, Sprite s, float x)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(x, 1.40f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = 4500;
        sr.color = new Color(1f, 0.1f, 0.1f, 0f);
        return sr;
    }

    void Visual()
    {
        float tA, tE;
        Sprite[] frames; float fps; bool animate;
        switch (Current)
        {
            case State.Presence: tA = 0.22f; tE = 0.55f; frames = fPresence; fps = presenceFps; animate = movedNow; break;
            case State.Stalk:    tA = 1f;    tE = 1f;    frames = fStalk;    fps = stalkFps;    animate = movedNow; break;
            case State.Hunt:     tA = 1f;    tE = 1f;    frames = fHunt;     fps = huntFps;     animate = movedNow; break;
            case State.Retreat:  tA = 0f;    tE = 0f;    frames = fRetreat;  fps = retreatFps;  animate = true;     break;
            default:             tA = 0f;    tE = 0f;    frames = fPresence; fps = 1f;          animate = false;    break;
        }
        if (animate) animTimer += Time.deltaTime * fps; else animTimer = 0f;
        body.sprite = frames[animate ? ((int)animTimer) % frames.Length : 0];

        if (stunTimer > 0f && Random.value < 0.4f) { tA *= 0.35f; tE *= 0.35f; }

        float dt = Time.deltaTime;
        alpha = Mathf.MoveTowards(alpha, tA, 1.2f * dt);
        eyesA = Mathf.MoveTowards(eyesA, tE, 1.5f * dt);

        blinkTimer -= dt;
        if (blinkTimer <= 0f)
        {
            blinkOff = !blinkOff;
            blinkTimer = blinkOff ? 0.15f : Random.Range(1.5f, 3.5f);
        }
        bool blinks = Current == State.Presence || Current == State.Stalk;
        float ea = (blinks && blinkOff) ? 0f : eyesA;
        if (!drawEyes) ea = 0f;

        body.color = new Color(1f, 1f, 1f, alpha);
        body.sortingOrder = aboveDarkness ? 4400 : Mathf.RoundToInt(-transform.position.y * 10f);

        float scale = (Current == State.Hunt ? 1.1f : 1f) * spriteScale;
        body.transform.localScale = new Vector3(scale, scale, 1f);

        // Kaki selalu menapak di titik entity, apa pun pivot sprite-nya
        float yOff = -body.sprite.bounds.min.y * scale;
        Vector2 jitter = Current == State.Retreat ? Random.insideUnitCircle * 0.04f : Vector2.zero;
        body.transform.localPosition = new Vector3(jitter.x, yOff + jitter.y, 0f);

        var ec = new Color(1f, 0.1f, 0.1f, ea);
        eyeL.color = ec; eyeR.color = ec;
        float es = Current == State.Hunt ? 1.5f : 1f;
        eyeL.transform.localScale = eyeR.transform.localScale = new Vector3(es, es, 1f);

        bool show = showStateLabel && (alpha > 0.02f || Current != State.Dormant);
        string nomorTeks = Semua.Count > 1 ? "#" + (nomor + 1) + " " : "";
        label.text = show ? nomorTeks + Current.ToString().ToUpper() + (stunTimer > 0f ? " (STUN)" : "") : "";
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Panel info di pojok kiri bawah layar (muncul saat tombol ` ditekan).
    // Hanya ada di editor dan Development Build, jadi tidak ikut ke build rilis.
    void OnGUI()
    {
        if (nomor != 0 || !showStateLabel || player == null) return;

        int berburu = 0;
        foreach (var e in Semua) if (e != null && e.Current == State.Hunt) berburu++;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("ENTITY   level " + Level + "   fase " + (ShiftClock.I != null ? ShiftClock.I.Phase : "-") +
                      "   kehadiran " + Mathf.RoundToInt(PresenceMeter) +
                      "   pemburu " + berburu + "/" + batasGelombang);
        foreach (var e in Semua)
        {
            if (e == null) continue;
            string info;
            if (e.Current == State.Dormant)
                info = "belum muncul";
            else
                info = "jarak " + Vector2.Distance(e.transform.position, player.position).ToString("0.0") +
                       " tile   lantai " + (Lantai(e.transform.position) == 0 ? "toko" : "basement");
            sb.AppendLine("#" + (e.nomor + 1) + "   " + e.Current.ToString().ToUpper() + "   " + info);
        }

        var style = new GUIStyle(GUI.skin.box);
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = 16;
        style.normal.textColor = Color.white;

        float h = 30f * (Semua.Count + 1);
        GUI.Box(new Rect(10f, Screen.height - h - 10f, 720f, h), sb.ToString(), style);
    }
#endif

    // Siluet placeholder (dipakai hanya kalau tidak ada satu pun gambar)
    static Sprite MakeBody()
    {
        const int W = 32, H = 52;
        var solid = new bool[W, H];
        Fill(solid, 10, 0, 14, 19);  Fill(solid, 18, 0, 22, 19);
        Fill(solid, 8, 19, 24, 38);
        Fill(solid, 4, 14, 7, 36);   Fill(solid, 25, 14, 28, 36);
        Fill(solid, 14, 36, 18, 40);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if ((x - 16) * (x - 16) + (y - 44) * (y - 44) <= 49) solid[x, y] = true;

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var fill = new Color(0.015f, 0.015f, 0.03f, 1f);
        var rim = new Color(0.12f, 0.14f, 0.24f, 1f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (!solid[x, y]) { tex.SetPixel(x, y, new Color(0, 0, 0, 0)); continue; }
                bool edge = !Get(solid, x - 1, y) || !Get(solid, x + 1, y) || !Get(solid, x, y - 1) || !Get(solid, x, y + 1);
                tex.SetPixel(x, y, edge ? rim : fill);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 32f);
    }

    static void Fill(bool[,] a, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                a[x, y] = true;
    }

    static bool Get(bool[,] a, int x, int y)
    {
        if (x < 0 || y < 0 || x >= a.GetLength(0) || y >= a.GetLength(1)) return false;
        return a[x, y];
    }

    static Sprite MakeEye()
    {
        var tex = new Texture2D(5, 3, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 5; x++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 5, 3), new Vector2(0.5f, 0.5f), 32f);
    }

    // ================= Tes cepat =================

    void ForceState(State s, Cap cap)
    {
        if (player == null) return;
        debugCap = cap;
        Vector2 p = (Vector2)player.position + new Vector2(-6f, 0f);
        for (int i = 0; i < 20 && !IsFree(p); i++)
            p = (Vector2)player.position + Random.insideUnitCircle.normalized * 6f;
        if (Current == State.Dormant) { transform.position = p; alpha = 0f; eyesA = 0f; }
        stunTimer = 0f; pendingRetreat = false;
        if (s == State.Retreat) EnterRetreat(); else Enter(s);
    }

    [ContextMenu("Tes: Presence")] void TesPresence() { ForceState(State.Presence, Cap.Presence); }
    [ContextMenu("Tes: Stalk")]    void TesStalk()    { ForceState(State.Stalk, Cap.Stalk); }
    [ContextMenu("Tes: Hunt")]     void TesHunt()     { ForceState(State.Hunt, Cap.Hunt); }
    [ContextMenu("Tes: Retreat")]  void TesRetreat()  { ForceState(State.Retreat, Cap.Hunt); }
    [ContextMenu("Tes: Kehadiran +25")] void TesPresenceBump() { AddPresence(25f); }
    [ContextMenu("Tes: Jumpscare")]     void TesJumpscare()    { JumpscareOverlay.Mainkan(); }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, stalkRange);
    }
}