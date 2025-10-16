using UnityEngine;

public class SplatInfo : MonoBehaviour
{
    // Culoarea actuala a petei (folosita si de alte scripturi, deci nu o stergem)
    public Color color = Color.white;

    // Proprietate alternativa, acelasi lucru ca mai sus (doar un alias)
    public Color currentColor
    {
        get => color;
        set => SetColor(value); // cand setam o culoare noua, folosim metoda de mai jos
    }

    // Metoda pentru a seta culoarea petei
    public void SetColor(Color c)
    {
        color = c; // salvam culoarea curenta
        Renderer renderer = GetComponent<Renderer>();  // cautam Renderer-ul atasat (necesar pentru a colora obiectul)
        if (renderer == null)
            return; // daca nu are renderer, iesim fara eroare

        // luam materialul
        Material mat = renderer.material;

        // in functie de tipul shader-ului, setam culoarea potrivita
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);  // URP/HDRP
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);      // Standard/Unlit
        else
            mat.color = c;                  // fallback general
    }

    // Alias pe stilul nou – face acelasi lucru ca SetColor
    public void ApplyColor(Color newColor)
    {
        SetColor(newColor);
    }
}
