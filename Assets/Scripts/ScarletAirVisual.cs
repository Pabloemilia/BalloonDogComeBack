using UnityEngine;

public sealed class ScarletAirVisual : MonoBehaviour
{
    static Material cherry, pearl;
    static GameObject model;
    Transform breeze;
    bool floating;

    public static void Attach(GameObject owner, float size, bool pooled)
    {
        if (!model) model = Resources.Load<GameObject>("Scarlet");
        if (!model) return;
        if (!cherry)
        {
            Shader shader = Resources.Load<Shader>("ScarletAir");
            cherry = new Material(shader);
            pearl = new Material(shader);
            pearl.SetFloat("_Pearl", 1);
        }
        foreach (var old in owner.GetComponentsInChildren<MeshRenderer>(true))
            old.enabled = false;
        var item = Instantiate(model, owner.transform, false);
        item.transform.localScale = Vector3.one * size;
        var visual = item.AddComponent<ScarletAirVisual>();
        visual.floating = pooled;
        foreach (var r in item.GetComponentsInChildren<MeshRenderer>())
        {
            bool wind = r.name == "Breeze";
            if (wind)
            {
                visual.breeze = r.transform;
                r.transform.localPosition += Vector3.down * .16f;
            }
            r.sharedMaterial = wind || r.name == "Wind" ? pearl : cherry;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void Update()
    {
        float phase = Time.time * 3 + transform.parent.position.z * .07f;
        if (floating) transform.localPosition = Vector3.up * (.105f * Mathf.Sin(phase));
        transform.rotation = Quaternion.Euler(0, 13 * Mathf.Sin(phase * .65f), 0);
        if (breeze) breeze.Rotate(Vector3.up, 105 * Time.deltaTime, Space.World);
    }
}
