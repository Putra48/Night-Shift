using UnityEngine;
using UnityEditor;

public static class SpotTools
{
    [MenuItem("Night Shift/Buat Titik Tugas (otomatis)")]
    static void Build()
    {
        var old = GameObject.Find("TitikTugas");
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("Titik Tugas",
                "TitikTugas sudah ada. Buat ulang? (posisi yang sudah kamu atur akan hilang)",
                "Buat ulang", "Batal")) return;
            Undo.DestroyObjectImmediate(old);
        }

        var root = new GameObject("TitikTugas");
        Undo.RegisterCreatedObjectUndo(root, "Titik Tugas");
        int n = 0;

        foreach (string nm in new[] { "Stok1", "Stok2", "Stok3" })
            n += Make(root.transform, nm, TaskSpot.Kind.Stok);
        foreach (string nm in new[] { "Chiller1", "Chiller2", "Chiller3" })
            n += Make(root.transform, nm, TaskSpot.Kind.Chiller);

        var tb = GameObject.Find("TitikBelanja");
        if (tb != null)
        {
            foreach (Transform c in tb.transform)
            {
                if (c.name.ToLower().Contains("chiller")) continue;
                string label = c.name.Replace("Titik_", "");
                var go = new GameObject("Spot_" + label);
                go.transform.SetParent(root.transform, false);
                go.transform.position = c.position;
                var s = go.AddComponent<TaskSpot>();
                s.kind = TaskSpot.Kind.Rak;
                s.label = label;
                n++;
            }
        }

        Selection.activeGameObject = root;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Titik tugas dibuat: " + n + ". Geser di Scene view sesuai keinginan, lalu Ctrl+S.");
    }

    static int Make(Transform parent, string objName, TaskSpot.Kind kind)
    {
        var o = GameObject.Find(objName);
        if (o == null) return 0;
        var go = new GameObject("Spot_" + objName);
        go.transform.SetParent(parent, false);
        go.transform.position = (Vector2)o.transform.position + new Vector2(0f, -0.8f);
        var s = go.AddComponent<TaskSpot>();
        s.kind = kind;
        s.label = objName;
        return 1;
    }
}