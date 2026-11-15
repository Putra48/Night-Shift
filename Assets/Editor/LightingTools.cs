using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LightingTools
{
    [MenuItem("Night Shift/Lampu/Pasang Sistem Lampu (Level 1)")]
    static void Install()
    {
        if (GameObject.Find("ZonaLampu") != null)
        {
            EditorUtility.DisplayDialog("Sistem Lampu", "Objek 'ZonaLampu' sudah ada di scene ini.", "OK");
            return;
        }

        var root = new GameObject("ZonaLampu");
        Undo.RegisterCreatedObjectUndo(root, "Pasang Sistem Lampu");

        // Pusat dan ukuran zona (ubah lewat Inspector / kotak kuning di Scene)
        MakeZone(root.transform, "Gudang",   new Vector2(15f, 15.5f), new Vector2(30f, 5f));
        MakeZone(root.transform, "Lorong A", new Vector2(5.5f, 6.5f), new Vector2(11f, 13f));
        MakeZone(root.transform, "Lorong B", new Vector2(16f, 6.5f),  new Vector2(10f, 13f));
        MakeZone(root.transform, "Kasir",    new Vector2(25.5f, 6.5f), new Vector2(9f, 13f));

        var panel = GameObject.Find("PanelBreaker");
        if (panel != null)
        {
            if (panel.GetComponent<BreakerPanel>() == null) Undo.AddComponent<BreakerPanel>(panel);
        }
        else Debug.LogWarning("Objek 'PanelBreaker' tidak ditemukan. Tambahkan komponen BreakerPanel secara manual.");

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            if (player.GetComponent<DarknessReveal>() == null) Undo.AddComponent<DarknessReveal>(player);
        }
        else Debug.LogWarning("Objek dengan tag Player tidak ditemukan.");

        if (GameObject.Find("Fenomena") == null)
        {
            var f = new GameObject("Fenomena");
            Undo.RegisterCreatedObjectUndo(f, "Fenomena");
            f.AddComponent<LightPhenomenon>();
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Sistem lampu terpasang. Atur posisi/ukuran zona (kotak kuning) lalu Ctrl+S.");
    }

    static void MakeZone(Transform parent, string label, Vector2 center, Vector2 size)
    {
        var go = new GameObject("Zona_" + label);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        var z = go.AddComponent<LightZone>();
        z.zoneName = label;
        z.size = size;
    }
}