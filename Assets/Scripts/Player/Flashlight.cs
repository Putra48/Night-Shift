using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Kerucut senter (Light 2D) yang mengikuti mouse. GDD: kerucut 90 derajat, radius 4 tile.
// Nyala/mati dan baterai diatur VitalsSystem lewat PlayerVitals.FlashlightOn / Battery.
public class Flashlight : MonoBehaviour
{
    [Header("Bentuk cahaya (GDD: 90 derajat, radius 4)")]
    public float radius = 4f;
    public float coneAngle = 90f;
    public float intensity = 1.4f;
    public Color color = new Color(1f, 0.93f, 0.72f);
    public Vector2 originOffset = new Vector2(0f, 0.6f);   // setinggi dada karakter

    [Header("Tes gelap (hanya untuk mencoba senter)")]
    public bool testDark = false;
    public float darkIntensity = 0.12f;

    Light2D beam;
    Light2D globalLight;
    float originalGlobal = -1f;
    Camera cam;

    void Start()
    {
        cam = Camera.main;

        var go = new GameObject("SenterCahaya");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = originOffset;

        beam = go.AddComponent<Light2D>();
        beam.lightType = Light2D.LightType.Point;
        beam.pointLightOuterRadius = radius;
        beam.pointLightInnerRadius = 0f;
        beam.pointLightOuterAngle = coneAngle;
        beam.pointLightInnerAngle = coneAngle * 0.5f;
        beam.falloffIntensity = 0.55f;
        beam.color = color;
        beam.intensity = intensity;
        beam.enabled = false;

        if (testDark)
        {
            foreach (var l in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (l.lightType == Light2D.LightType.Global)
                {
                    globalLight = l;
                    originalGlobal = l.intensity;
                    l.intensity = darkIntensity;
                    break;
                }
            }
        }
    }

    void OnDestroy()
    {
        if (globalLight != null && originalGlobal >= 0f) globalLight.intensity = originalGlobal;
    }

    void Update()
    {
        if (beam == null) return;

        bool on = PlayerVitals.FlashlightOn && PlayerVitals.Battery > 0f;
        beam.enabled = on;
        if (!on) return;

        // arah ke mouse
        if (cam == null) cam = Camera.main;
        var mouse = Mouse.current;
        if (cam != null && mouse != null)
        {
            Vector2 sp = mouse.position.ReadValue();
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, -cam.transform.position.z));
            Vector2 dir = (Vector2)w - (Vector2)beam.transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                beam.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            }
        }

        // baterai < 20%: cahaya berkedip
        float f = 1f;
        if (PlayerVitals.Battery < 20f)
            f = Random.value < 0.08f ? 0.35f : 1f;
        beam.intensity = intensity * f;
    }
}