using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class SplatInfo : MonoBehaviour
{
    public Color color = Color.white;

    public void SetColor(Color c){
        color = c;
        var r = GetComponent<Renderer>();
        if (r && r.material.HasProperty("_Color")) r.material.color = c;
    }
}
