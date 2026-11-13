using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    public float yOffset = 0f;

    void Update()
    {
        GetComponent<SpriteRenderer>().sortingOrder =
            Mathf.RoundToInt(-(transform.position.y + yOffset) * 10f);
    }
}