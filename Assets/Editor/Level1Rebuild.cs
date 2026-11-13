using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Level1Rebuild
{
    const string Dir = "Assets/Sprites/Pixel/day/";

    struct F
    {
        public string name, sprite;
        public float x, y, cw, cd, yOff;
        public bool solid;
        public F(string name, string sprite, float x, float y, float cw, float cd, float yOff = 0f, bool solid = true)
        {
            this.name = name; this.sprite = sprite; this.x = x; this.y = y;
            this.cw = cw; this.cd = cd; this.yOff = yOff; this.solid = solid;
        }
    }

    static readonly F[] Furn =
    {
        new F("Rak1", "shelf_AB_6x2", 4, 7, 6, 2),
        new F("Rak2", "shelf_AB_6x2", 18, 7, 6, 2),
        new F("Rak3", "shelf_AB_6x2", 4, 4, 6, 2),
        new F("Rak4", "shelf_AB_6x2", 18, 4, 6, 2),
        new F("Chiller1", "chiller_2x3", 2, 10, 2, 3),
        new F("Chiller2", "chiller_2x3", 5, 10, 2, 3),
        new F("Chiller3", "chiller_2x3", 8, 10, 2, 3),
        new F("MejaKasir", "counter_kasir_7x2", 26, 9, 7, 2),
        new F("Kasir", "register_1x1", 23.5f, 10.95f, 0, 0, -2f, false),
        new F("Timbangan", "scale_1x1", 24.8f, 10.95f, 0, 0, -2f, false),
        new F("Keranjang", "baskets_1x1", 28f, 10.95f, 0, 0, -2f, false),
        new F("RakPromo", "gondola_small_3x2", 18.5f, 11, 3, 2),
        new F("Hide1", "pallet_boxes_2x2", 9, 7, 2, 2),
        new F("Hide2", "pallet_boxes_2x2", 28.5f, 2, 2, 2),
        new F("Hide3", "pallet_boxes_2x2", 21, 11, 2, 2),
        new F("Hide4", "locker_2x3", 25.5f, 15, 2, 2),
        new F("Stok1", "stok_2x2", 3, 15, 2, 2),
        new F("Stok2", "stok_2x2", 6, 15, 2, 2),
        new F("Stok3", "stok_2x2", 9, 15, 2, 2),
        new F("PanelBreaker", "panel_breaker_4x1", 19, 16, 4, 1),
    };

    [MenuItem("Night Shift/Bangun Ulang Map Level 1")]
    static void Build()
    {
        if (!EditorUtility.DisplayDialog("Bangun Ulang Map Level 1",
            "Ini membuat map di scene yang sedang terbuka. Pastikan ini scene BARU (Level1_Ekonomi_baru). Lanjut?",
            "Lanjut", "Batal")) return;

        foreach (string n in new[] { "Floor", "Walls", "Furniture", "Batas", "Player", "TaskManager" })
        {
            var old = GameObject.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        var floor = Group("Floor");
        var walls = Group("Walls");
        var furn = Group("Furniture");
        var batas = Group("Batas");

        // ---- Lantai ----
        var f1 = Spr("floor_checker", floor.transform, "floor_checker", 15, 6.5f, -1000);
        Tiled(f1, 30, 13);
        var f2 = Spr("floor_warehouse", floor.transform, "floor_warehouse", 15, 15.5f, -1000);
        Tiled(f2, 30, 5);

        // ---- Dinding (urutan gambar tetap, selalu di belakang karakter) ----
        var w1 = Spr("wall_storage", walls.transform, "wall_storage", 15, 17f, -900);
        Tiled(w1, 30, 1.5f);
        var w2 = Spr("wall_store1", walls.transform, "wall_store", 6, 12.3f, -900);
        Tiled(w2, 12, 1.5f);
        Collider(w2, 12, 1, 0, 1f);
        var w3 = Spr("wall_store2", walls.transform, "wall_store", 23, 12.3f, -900);
        Tiled(w3, 14, 1.5f);
        Collider(w3, 14, 1, 0, 1f);

        // ---- Furnitur ----
        foreach (var f in Furn)
        {
            var go = Spr(f.name, furn.transform, f.sprite, f.x, f.y, 0);
            var ys = go.AddComponent<YSort>();
            ys.yOffset = f.yOff;
            if (f.solid) Collider(go, f.cw, f.cd, 0, f.cd / 2f);
        }

        // ---- Pintu ----
        MakeDoor(furn.transform, "PintuKiri", "door_glass_2x3", 11, 0, false);
        MakeDoor(furn.transform, "PintuKanan", "door_glass_2x3", 13, 0, false);
        MakeDoor(furn.transform, "PintuGudang1", "shutter_2x1_5", 13, 13, true);
        MakeDoor(furn.transform, "PintuGudang2", "shutter_2x1_5", 15, 13, true);

        // ---- Batas map ----
        Box("Batas_Atas", batas.transform, 15, 17.5f, 30, 1);
        Box("Batas_BawahKiri", batas.transform, 5, 0.5f, 10, 1);
        Box("Batas_BawahKanan", batas.transform, 22, 0.5f, 16, 1);
        Box("Batas_Kiri", batas.transform, 0.5f, 9, 1, 18);
        Box("Batas_Kanan", batas.transform, 29.5f, 9, 1, 18);

        // ---- Player ----
        var p = new GameObject("Player");
        Undo.RegisterCreatedObjectUndo(p, "Player");
        p.tag = "Player";
        p.transform.position = new Vector3(12, 5, 0);
        var psr = p.AddComponent<SpriteRenderer>();
        psr.sprite = Load("player_down_idle");
        var rb = p.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var pc = p.AddComponent<BoxCollider2D>();
        pc.size = new Vector2(0.5f, 0.3f);
        pc.offset = new Vector2(0f, 0.15f);
        p.AddComponent<PlayerController>();
        p.AddComponent<CharacterAnimator>();
        p.AddComponent<VitalsSystem>();
        p.AddComponent<TaskInteractor>();

        // ---- Kamera ----
        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.transform.position = new Vector3(15, 9, -10);
            var cf = cam.GetComponent<CameraFollow>();
            if (cf == null) cf = cam.gameObject.AddComponent<CameraFollow>();
            var so = new SerializedObject(cf);
            var t = so.FindProperty("target");
            if (t != null) t.objectReferenceValue = p.transform;
            var ms = so.FindProperty("mapSize");
            if (ms != null)
            {
                if (ms.propertyType == SerializedPropertyType.Vector2) ms.vector2Value = new Vector2(30, 18);
                else if (ms.propertyType == SerializedPropertyType.Vector2Int) ms.vector2IntValue = new Vector2Int(30, 18);
            }
            so.ApplyModifiedProperties();
        }

        // ---- TaskManager ----
        var tm = new GameObject("TaskManager");
        Undo.RegisterCreatedObjectUndo(tm, "TaskManager");
        tm.AddComponent<TaskManager>();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Map Level 1 dibangun. Tekan Ctrl+S, lalu jalankan menu 1, 3, Titik Tugas, dan HUD.");
    }

    // ---------- helper ----------
    static Sprite Load(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
        if (s == null) Debug.LogWarning("Sprite tidak ditemukan: " + Dir + name + ".png");
        return s;
    }

    static GameObject Group(string name)
    {
        var g = new GameObject(name);
        g.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(g, name);
        return g;
    }

    static GameObject Spr(string name, Transform parent, string sprite, float x, float y, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load(sprite);
        sr.sortingOrder = order;
        return go;
    }

    static void Tiled(GameObject go, float w, float h)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(w, h);
    }

    static BoxCollider2D Collider(GameObject go, float w, float d, float ox, float oy)
    {
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(w, d);
        bc.offset = new Vector2(ox, oy);
        return bc;
    }

    static void Box(string name, Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(w, h);
    }

    static void MakeDoor(Transform parent, string name, string sprite, float x, float y, bool nearPlayer)
    {
        var go = Spr(name, parent, sprite, x, y, 0);
        go.AddComponent<YSort>();
        var bc = Collider(go, 2, 1, 0, 0.5f);

        var d = go.AddComponent<Door>();
        var so = new SerializedObject(d);
        var p = so.FindProperty("closedSprite");
        if (p != null) p.objectReferenceValue = go.GetComponent<SpriteRenderer>().sprite;
        p = so.FindProperty("blocker");
        if (p != null) p.objectReferenceValue = bc;
        p = so.FindProperty("openNearPlayer");
        if (p != null) p.boolValue = nearPlayer;
        so.ApplyModifiedProperties();
    }
}