using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu bantu: Night Shift > 0..3  (jalankan berurutan)
public static class CharacterTools
{
    const string Dir = "Assets/Sprites/Pixel/day/";
    const string PrefabDir = "Assets/Prefabs/Customers";

    static Sprite Load(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + name + ".png");
        if (s == null) Debug.LogError("Sprite tidak ditemukan: " + Dir + name + ".png (sudah menjalankan menu 0?)");
        return s;
    }

    static CharacterAnimator.DirSprites Set(string prefix, string dir)
    {
        var s = new CharacterAnimator.DirSprites();
        s.idle = Load(prefix + "_" + dir + "_idle");
        s.walk1 = Load(prefix + "_" + dir + "_walk1");
        s.walk2 = Load(prefix + "_" + dir + "_walk2");
        s.reach = Load(prefix + "_" + dir + "_reach");
        return s;
    }

    static void Fill(CharacterAnimator a, string prefix)
    {
        a.down = Set(prefix, "down");
        a.up = Set(prefix, "up");
        a.left = Set(prefix, "left");
        a.right = Set(prefix, "right");
    }

    [MenuItem("Night Shift/0 - Atur Impor Sprite Karakter")]
    public static void FixImport()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/Pixel/day" });
        int n = 0;
        foreach (string g in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(g);
            string name = Path.GetFileNameWithoutExtension(path);
            if (!(name.StartsWith("player_") || name.StartsWith("customer"))) continue;

            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 32;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;

            var ts = new TextureImporterSettings();
            ti.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            ts.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            ti.SetTextureSettings(ts);
            ti.SaveAndReimport();
            n++;
        }
        Debug.Log("Impor sprite karakter diatur: " + n + " file.");
    }

    [MenuItem("Night Shift/1 - Pasang Animasi Pemain")]
    public static void SetupPlayer()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) { Debug.LogError("Objek ber-tag Player tidak ditemukan di scene."); return; }

        var anim = p.GetComponent<CharacterAnimator>();
        if (anim == null) anim = p.AddComponent<CharacterAnimator>();
        Fill(anim, "player");

        var sr = p.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = Load("player_down_idle");

        var fx = p.GetComponent("PlayerWalkEffect");   // efek lama (kalau ada) dilepas
        if (fx != null) Object.DestroyImmediate(fx);
        p.transform.localScale = Vector3.one;

        EditorUtility.SetDirty(p);
        EditorSceneManager.MarkSceneDirty(p.scene);
        Debug.Log("Animasi pemain terpasang.");
    }

    [MenuItem("Night Shift/2 - Buat Prefab Pelanggan")]
    public static void CreateCustomerPrefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Customers");

        for (int i = 1; i <= 3; i++)
        {
            string prefix = "customer" + i;
            var go = new GameObject("Customer" + i);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Load(prefix + "_down_idle");
            var anim = go.AddComponent<CharacterAnimator>();
            Fill(anim, prefix);
            go.AddComponent<CustomerAI>();
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Customer" + i + ".prefab");
            Object.DestroyImmediate(go);
        }
        AssetDatabase.Refresh();
        Debug.Log("3 prefab pelanggan dibuat di " + PrefabDir);
    }

    static Transform Marker(string name, Transform parent, float x, float y)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        return go.transform;
    }

    [MenuItem("Night Shift/3 - Pasang Sistem Pelanggan")]
    public static void SetupCustomerSystem()
    {
        if (GameObject.Find("CustomerSystem") != null)
        {
            Debug.LogWarning("CustomerSystem sudah ada. Hapus dulu kalau ingin dibuat ulang.");
            return;
        }

        var root = new GameObject("CustomerSystem");
        Undo.RegisterCreatedObjectUndo(root, "Customer System");

        var spawn = Marker("Spawn_LuarPintu", root.transform, 12f, -1.2f);
        var entrance = Marker("Masuk_DalamPintu", root.transform, 12f, 1.7f);
        var queue = Marker("Antre_DepanKasir", root.transform, 26f, 8.6f);
        var service = Marker("TitikLayanan_BelakangKasir", root.transform, 26f, 12.4f);

        var shop = new GameObject("TitikBelanja");
        shop.transform.SetParent(root.transform, false);
        Marker("Titik_Rak1", shop.transform, 4f, 6f);
        Marker("Titik_Rak2", shop.transform, 18f, 6f);
        Marker("Titik_Rak3", shop.transform, 4f, 2f);
        Marker("Titik_Chiller", shop.transform, 5f, 9.4f);
        Marker("Titik_RakPromo", shop.transform, 18.5f, 10.2f);

        root.AddComponent<TileNav>();

        var sp = root.AddComponent<CustomerSpawner>();
        sp.spawnPoint = spawn;
        sp.entrancePoint = entrance;
        sp.queuePoint = queue;
        sp.shopPointsRoot = shop.transform;

        var prefabs = new System.Collections.Generic.List<CustomerAI>();
        for (int i = 1; i <= 3; i++)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Customer" + i + ".prefab");
            if (pf != null) prefabs.Add(pf.GetComponent<CustomerAI>());
        }
        sp.customerPrefabs = prefabs.ToArray();

        var doors = new System.Collections.Generic.List<Door>();
        foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
            if (!d.openNearPlayer) doors.Add(d);
        sp.entranceDoors = doors.ToArray();

        var sc = root.AddComponent<ServiceCounter>();
        sc.servicePoint = service;

        var old = GameObject.Find("Customer");
        if (old != null && old != root) { old.SetActive(false); Debug.Log("Objek 'Customer' lama dinonaktifkan."); }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Sistem pelanggan terpasang. Geser titik-titik (lingkaran warna di Scene view) sesuai peta Anda.");
    }
}
