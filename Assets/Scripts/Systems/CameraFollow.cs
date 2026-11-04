using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 mapSize = new Vector2(30f, 18f);

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;

        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        float x = mapSize.x <= halfW * 2f
            ? mapSize.x * 0.5f
            : Mathf.Clamp(target.position.x, halfW, mapSize.x - halfW);

        float y = mapSize.y <= halfH * 2f
            ? mapSize.y * 0.5f
            : Mathf.Clamp(target.position.y + 0.75f, halfH, mapSize.y - halfH);

        transform.position = new Vector3(x, y, -10f);
    }
}
