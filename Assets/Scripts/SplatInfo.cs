using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class SplatInfo : MonoBehaviour
{
    public Color color = Color.white;

    public void SetColor(Color c)
    {
        color = c;
        var r = GetComponent<Renderer>();
        if (!r) return;

        var m = r.material; // instanced
        if      (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        else if (m.HasProperty("_Color"))     m.SetColor("_Color", c);
        else                                   m.color = c;
    }
}
