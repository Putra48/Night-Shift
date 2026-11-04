using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menyusun scene Level 1 otomatis sesuai blueprint (30 x 18 tile, 1 tile = 1 unit).
// Pakai: buka scene Level1 (kosong) -> menu  Night Shift > Build Level 1
public static class Level1Builder
{
    const string SpriteDir = "Assets/Sprites/Pixel/day/";
    const int MapW = 30;
    const int MapH = 18;
    // Baris 5 pada denah: '#' = dinding, '.' = bukaan (pintu antar-ruangan)
    const string Row5 = "########....######....########";

    struct Item
    {
        public string name, sprite;
        public int tx, ty, w, d;
        public Item(string name, string sprite, int tx, int ty, int w, int d)
        {
            this.name = name; this.sprite = sprite;
            this.tx = tx; this.ty = ty; this.w = w; this.d = d;
        }
    }

    static readonly Item[] Solids =
    {
        new Item("Stok1", "stok_2x2", 3, 2, 2, 2),
        new Item("Stok2", "stok_2x2", 6, 2, 2, 2),
        new Item("PanelBreaker", "panel_breaker_4x1", 12, 2, 4, 1),
        new Item("Hiding1_Locker", "locker_2x3", 24, 2, 2, 2),
        new Item("RakLorongA", "shelf_AB_6x2", 2, 7, 6, 2),
        new Item("RakLorongB", "shelf_AB_6x2", 12, 7, 6, 2),
        new Item("PromoKiri", "gondola_small_3x2", 22, 7, 3, 2),
        new Item("PromoKanan", "gondola_small_3x2", 25, 7, 3, 2),
        new Item("Hiding2_Boks", "pallet_boxes_2x2", 9, 10, 2, 2),
        new Item("Hiding3_Boks", "pallet_boxes_2x2", 19, 10, 2, 2),
        new Item("Hiding4_Boks", "pallet_boxes_2x2", 3, 14, 2, 2),
        new Item("Chiller", "chiller_2x3", 28, 10, 2, 3),
        new Item("CounterKasir", "counter_kasir_7x2", 20, 14, 7, 2),
        new Item("Troli", "cart_1x1", 11, 16, 1, 1),
        new Item("TongSampah", "trash_1x1", 17, 16, 1, 1),
        new Item("Tanaman", "plant_1x1_5", 27, 16, 1, 1),
    };

    static Sprite Load(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
        if (s == null) Debug.LogError("Sprite tidak ditemukan: " + SpriteDir + name + ".png");
        return s;
    }

    static int OrderOf(float bottomY)
    {
        return Mathf.RoundToInt(-bottomY * 10f);
    }

    static GameObject MakeSprite(string name, Transform parent, string sprite, float x, float bottomY, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, bottomY, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load(sprite);
        sr.sortingOrder = order;
        return go;
    }

    static void AddBox(GameObject go, Vector2 offset, Vector2 size)
    {
        var c = go.AddComponent<BoxCollider2D>();
        c.offset = offset;
        c.size = size;
    }

    static void MakeBlock(Transform parent, string name, float cx, float cy, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cx, cy, 0f);
        var c = go.AddComponent<BoxCollider2D>();
        c.size = new Vector2(w, h);
    }

    static void MakeFloor(Transform parent, string sprite, float cx, float cy, float w, float h)
    {
        var go = new GameObject("Floor_" + sprite);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cx, cy, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load(sprite);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(w, h);
        sr.sortingOrder = -1000;
    }

    [MenuItem("Night Shift/Build Level 1")]
    public static void Build()
    {
        var old = GameObject.Find("Level1_Root");
        if (old != null) Object.DestroyImmediate(old);

        var rootGo = new GameObject("Level1_Root");
        var root = rootGo.transform;

        // ---- Lantai ----
        // Gudang: baris 1-4 (y 13..17), Toko: baris 5-16 (y 1..13), x 1..29
        MakeFloor(root, "floor_warehouse", 15f, 15f, 28f, 4f);
        MakeFloor(root, "floor_checker", 15f, 7f, 28f, 12f);

        // ---- Dinding ----
        for (int x = 0; x < MapW; x++)
            MakeSprite("WallTop", root, "wall_storage", x + 0.5f, 16.5f, OrderOf(16.5f));

        for (int x = 0; x < MapW; x++)
        {
            if (Row5[x] != '#') continue;
            var w = MakeSprite("WallMid", root, "wall_store", x + 0.5f, 12f, OrderOf(12f));
            AddBox(w, new Vector2(0f, 0.75f), new Vector2(1f, 1.5f));
        }

        // Batas luar (tidak terlihat)
        MakeBlock(root, "Batas_Atas", 15f, 17.25f, 30f, 1.5f);
        MakeBlock(root, "Batas_Bawah", 15f, 0.5f, 30f, 1f);
        MakeBlock(root, "Batas_Kiri", 0.5f, 9f, 1f, 18f);
        MakeBlock(root, "Batas_Kanan", 29.5f, 9f, 1f, 18f);

        // ---- Objek solid (punya tabrakan) ----
        foreach (var it in Solids)
        {
            float bottomY = MapH - (it.ty + it.d);
            float cx = it.tx + it.w * 0.5f;
            var go = MakeSprite(it.name, root, it.sprite, cx, bottomY, OrderOf(bottomY));
            AddBox(go, new Vector2(0f, it.d * 0.5f), new Vector2(it.w, it.d));
        }

        // ---- Pintu masuk (dekorasi) ----
        MakeSprite("PintuKiri", root, "door_glass_2x3", 14f, 0f, OrderOf(0f));
        MakeSprite("PintuKanan", root, "door_glass_2x3", 16f, 0f, OrderOf(0f));

        // ---- Barang di atas counter ----
        float counterBottom = MapH - 16f;           // 2
        int onCounter = OrderOf(counterBottom) + 5; // digambar di atas counter
        float itemY = MapH - 14f - 0.5625f;
        MakeSprite("Register", root, "register_1x1", 21.5f, itemY, onCounter);
        MakeSprite("Keranjang", root, "baskets_1x1", 23.5f, itemY, onCounter);
        MakeSprite("Timbangan", root, "scale_1x1", 25.5f, itemY, onCounter);

        // ---- Customer (NPC diam, dipakai untuk mekanik kasir) ----
        MakeSprite("Customer", root, "customer_down", 23.5f, 1f, OrderOf(1f));

        // ---- Pemain ----
        var player = new GameObject("Player");
        player.transform.SetParent(root, false);
        player.transform.position = new Vector3(14.5f, 6f, 0f);
        player.tag = "Player";

        var psr = player.AddComponent<SpriteRenderer>();
        psr.sprite = Load("player_up");

        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = player.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.5f, 0.3f);
        col.offset = new Vector2(0f, 0.15f);

        var pc = player.AddComponent<PlayerController>();
        pc.spriteUp = Load("player_up");
        pc.spriteDown = Load("player_down");
        pc.spriteLeft = Load("player_left");
        pc.spriteRight = Load("player_right");

        // ---- Kamera ----
        var cam = Camera.main;
        if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(24, 25, 32, 255);
            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.mapSize = new Vector2(MapW, MapH);
            cam.transform.position = new Vector3(15f, 9f, -10f);
        }
        else
        {
            Debug.LogWarning("Kamera tidak ditemukan di scene.");
        }

        EditorSceneManager.MarkSceneDirty(rootGo.scene);
        Selection.activeGameObject = rootGo;
        Debug.Log("Level 1 selesai disusun. Simpan scene dengan Ctrl+S.");
    }
}
