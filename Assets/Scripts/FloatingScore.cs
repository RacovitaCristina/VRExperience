using System.Collections;
using UnityEngine;
using TMPro;

public class FloatingScore : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] TMP_Text label;

    [Header("Anim")]
    [SerializeField] float lifetime = 1.0f;
    [SerializeField] float rise = 0.25f;         // cât urcă în sus
    [SerializeField] float startScale = 0.6f;
    [SerializeField] float endScale = 0.9f;

    public void Init(int amount, Vector3 worldPos, Vector3 surfaceNormal, Color color)
    {
        // poziționare ușor „ieșită” din perete ca să nu clipească în z-buffer
        transform.position = worldPos + surfaceNormal * 0.02f;

        if (label == null) label = GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = (amount >= 0 ? "+" : "") + amount.ToString();
            label.color = new Color(color.r, color.g, color.b, 1f);
        }

        // ne uităm spre cameră din start
        FaceCamera();

        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        float t = 0f;
        var startPos = transform.position;

        while (t < lifetime)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / lifetime);

            // urcă, scalează, estompează
            transform.position = startPos + Vector3.up * (rise * u);
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, u);

            if (label != null) label.alpha = 1f - u;

            FaceCamera();
            yield return null;
        }

        Destroy(gameObject);
    }

    void FaceCamera()
    {
        var cam = Camera.main;
        if (!cam) return;
        // billboard simplu
        transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
    }
}
