using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager I { get; private set; }
    [SerializeField] TMP_Text scoreText;
    int total;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        Refresh();
    }

    public void Add(int amount)
    {
        total += Mathf.Max(0, amount);
        Refresh();
    }

    void Refresh() { if (scoreText) scoreText.text = $"Score: {total}"; }
}
