using System.Collections.Generic;
using UnityEngine;

// Pencari jalan sederhana untuk pelanggan. Peta dipindai otomatis dari semua collider di scene,
// jadi pelanggan berjalan melewati lorong dan menghindari rak, chiller, dan dinding.
public class TileNav : MonoBehaviour
{
    public static TileNav Instance { get; private set; }

    public Vector2 mapSize = new Vector2(30f, 18f);
    public float cellSize = 0.5f;
    public float agentRadius = 0.3f;

    int w, h;
    bool[] blocked;

    void Awake() { Instance = this; }
    void Start() { Build(); }

    public void Build()
    {
        Physics2D.SyncTransforms();
        w = Mathf.RoundToInt(mapSize.x / cellSize);
        h = Mathf.RoundToInt(mapSize.y / cellSize);
        blocked = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                blocked[y * w + x] = IsBlockedAt(CellCenter(x, y));
    }

    bool IsBlockedAt(Vector2 p)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(p, agentRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i];
            if (c.isTrigger) continue;
            if (c.CompareTag("Player")) continue;
            if (c.GetComponent<Door>() != null) continue;
            return true;
        }
        return false;
    }

    Vector2 CellCenter(int x, int y)
    {
        return new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);
    }

    void ToCell(Vector2 p, out int x, out int y)
    {
        x = Mathf.Clamp(Mathf.FloorToInt(p.x / cellSize), 0, w - 1);
        y = Mathf.Clamp(Mathf.FloorToInt(p.y / cellSize), 0, h - 1);
    }

    bool Free(int x, int y)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return false;
        return !blocked[y * w + x];
    }

    bool NearestFree(ref int x, ref int y)
    {
        if (Free(x, y)) return true;
        for (int r = 1; r <= 12; r++)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                    if (Free(x + dx, y + dy)) { x += dx; y += dy; return true; }
                }
            }
        }
        return false;
    }

    bool LineFree(Vector2 a, Vector2 b)
    {
        float dist = Vector2.Distance(a, b);
        int steps = Mathf.CeilToInt(dist / (cellSize * 0.5f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, steps == 0 ? 0f : (float)i / steps);
            int cx, cy;
            ToCell(p, out cx, out cy);
            if (!Free(cx, cy)) return false;
        }
        return true;
    }

    float Heur(int a, int b)
    {
        float dx = Mathf.Abs(a % w - b % w);
        float dy = Mathf.Abs(a / w - b / w);
        return (dx + dy) + (1.414f - 2f) * Mathf.Min(dx, dy);
    }

    public List<Vector2> FindPath(Vector2 from, Vector2 to)
    {
        var result = new List<Vector2>();
        if (blocked == null) { result.Add(to); return result; }

        int sx, sy, gx, gy;
        ToCell(from, out sx, out sy);
        ToCell(to, out gx, out gy);
        int ogx = gx, ogy = gy;
        if (!NearestFree(ref sx, ref sy) || !NearestFree(ref gx, ref gy)) { result.Add(to); return result; }
        bool goalMoved = (gx != ogx || gy != ogy);

        int n = w * h;
        var g = new float[n];
        var parent = new int[n];
        var closed = new bool[n];
        for (int i = 0; i < n; i++) { g[i] = float.MaxValue; parent[i] = -1; }

        int start = sy * w + sx;
        int goal = gy * w + gx;
        g[start] = 0f;
        var open = new List<int>();
        open.Add(start);

        while (open.Count > 0)
        {
            int bi = 0;
            float bf = float.MaxValue;
            for (int i = 0; i < open.Count; i++)
            {
                float f = g[open[i]] + Heur(open[i], goal);
                if (f < bf) { bf = f; bi = i; }
            }
            int cur = open[bi];
            open.RemoveAt(bi);
            if (cur == goal) break;
            closed[cur] = true;

            int cx = cur % w, cy = cur / w;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cx + dx, ny = cy + dy;
                    if (!Free(nx, ny)) continue;
                    if (dx != 0 && dy != 0 && (!Free(cx + dx, cy) || !Free(cx, cy + dy))) continue;
                    int nid = ny * w + nx;
                    if (closed[nid]) continue;
                    float ng = g[cur] + ((dx != 0 && dy != 0) ? 1.414f : 1f);
                    if (ng < g[nid])
                    {
                        g[nid] = ng;
                        parent[nid] = cur;
                        if (!open.Contains(nid)) open.Add(nid);
                    }
                }
            }
        }

        if (parent[goal] == -1 && goal != start) { result.Add(to); return result; }

        var cells = new List<int>();
        for (int c = goal; c != -1; c = parent[c]) cells.Add(c);
        cells.Reverse();

        var pts = new List<Vector2>();
        for (int i = 0; i < cells.Count; i++) pts.Add(CellCenter(cells[i] % w, cells[i] / w));

        // rapikan jalur: lewati titik yang tidak perlu
        int i0 = 0;
        while (i0 < pts.Count - 1)
        {
            int j = pts.Count - 1;
            while (j > i0 + 1 && !LineFree(pts[i0], pts[j])) j--;
            result.Add(pts[j]);
            i0 = j;
        }
        if (result.Count == 0) result.Add(pts[pts.Count - 1]);
        if (!goalMoved) result[result.Count - 1] = to;
        return result;
    }
}
