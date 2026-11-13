using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ColliderTools
{
    // objek yang tidak perlu collider (dekorasi / pintu)
    static bool Skip(string n)
    {
        return n.StartsWith("register") || n.StartsWith("baskets") || n.StartsWith("scale") ||
               n.StartsWith("door") || n.StartsWith("shutter");
    }

    [MenuItem("Night Shift/Pasang Collider Furniture (otomatis)")]
    public static void AutoColliders()
    {
        var root = GameObject.Find("Furniture");
        if (root == null)
        {
            Debug.LogError("Objek 'Furniture' tidak ditemukan di scene.");
            return;
        }

        int count = 0;
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null) continue;
            if (sr.GetComponent<Door>() != null) continue;

            string s = sr.sprite.name;
            if (Skip(s)) continue;

            var m = Regex.Match(s, @"(\d+)x(\d+)");
            if (!m.Success) continue;

            int w = int.Parse(m.Groups[1].Value);
            int d = int.Parse(m.Groups[2].Value);
            if (s.StartsWith("locker")) d = 2;   // lemari: dasarnya 2 tile

            var col = sr.GetComponent<BoxCollider2D>();
            if (col == null) col = Undo.AddComponent<BoxCollider2D>(sr.gameObject);
            col.isTrigger = false;
            col.size = new Vector2(w, d);
            col.offset = new Vector2(0f, d * 0.5f);
            EditorUtility.SetDirty(sr.gameObject);
            count++;
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Collider dipasang/diperbarui pada " + count + " objek furniture.");
    }
}