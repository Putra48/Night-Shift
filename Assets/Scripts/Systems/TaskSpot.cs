using UnityEngine;

public class TaskSpot : MonoBehaviour
{
    public enum Kind { Stok, Rak, Chiller }
    public Kind kind;
    public string label = "";   // nama yang tampil di tugas, mis. "Rak1"

    void OnDrawGizmos()
    {
        Color c = kind == Kind.Stok ? new Color(1f, 0.6f, 0.1f)
                : kind == Kind.Rak ? new Color(0.2f, 0.9f, 1f)
                : new Color(0.4f, 0.6f, 1f);
        Gizmos.color = c;
        Gizmos.DrawWireSphere(transform.position, 0.35f);
        Gizmos.DrawLine(transform.position + Vector3.left * 0.5f, transform.position + Vector3.right * 0.5f);
#if UNITY_EDITOR
        UnityEditor.Handles.color = c;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.6f, kind + " " + label);
#endif
    }
}