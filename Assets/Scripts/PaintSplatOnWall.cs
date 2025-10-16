using System.Collections;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Renderer))]
public class PaintSplatOnWall : MonoBehaviour
{
    [Header("Refs")]
    public string wallTag = "Wall";
    public Transform wall;               // opțional, dacă vrei distanța față de centrul peretelui
    public GameObject splatPrefab;       // Quad + SplatInfo + material colorabil
    public ThrowableTracker tracker;     // reține poziția la release

    [Header("Scoring")]
    public int pointsPerMeter = 10;      // bază: distanță * factor
    public float overlapRadius = 0.18f;  // pentru căutare pete în jurul impactului
    public int comboBaseBonus = 10;      // bonus pentru o combinație validă
    public bool countAllCombos = false;  // true = adună toate bonusurile; false = doar maximul

    [Header("Respawn")]
    public Transform respawnPoint;
    public float respawnDelay = 0.1f;

    Renderer ballRenderer;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        ballRenderer = GetComponent<Renderer>();
        if (!tracker) tracker = GetComponent<ThrowableTracker>();
    }

    void OnCollisionEnter(Collision col)
    {
        if (!col.collider || !col.collider.CompareTag(wallTag) || !splatPrefab) return;

        // punct și normală de impact
        var contact = col.GetContact(0);
        Vector3 hitPt = contact.point;
        Vector3 hitN  = contact.normal;

        // instanțiem splat (mic offset anti z-fighting)
        var splat = Instantiate(
            splatPrefab,
            hitPt + hitN * 0.005f,
            Quaternion.LookRotation(-hitN, Vector3.up)
        );
        splat.transform.SetParent(col.transform, true);

        // look random ușor
        float randScale = Random.Range(0.18f, 0.28f);
        splat.transform.localScale = Vector3.one * randScale;
        splat.transform.Rotate(0, 0, Random.Range(0f, 360f));

        // asigurăm desenarea deasupra peretelui
        var rend = splat.GetComponent<Renderer>();
        if (rend) rend.material.renderQueue = 3100;

        // culoarea mingii -> culoarea petei
        Color c = Color.white;
        if (ballRenderer)
        {
            var m = ballRenderer.material;
            if      (m.HasProperty("_BaseColor")) c = m.GetColor("_BaseColor");
            else if (m.HasProperty("_Color"))     c = m.GetColor("_Color");
            else                                  c = m.color;
        }
        var si = splat.GetComponent<SplatInfo>();
        if (si) si.SetColor(c);

        // === SCOR: distanță + bonus combinații de culori ===
        if (tracker && tracker.wasReleased)
        {
            // distanță reală: de la release la punctul de impact (nu centrul peretelui)
            float dist = Vector3.Distance(tracker.releasePos, hitPt);
            int baseScore = Mathf.RoundToInt(dist * pointsPerMeter);

            // căutăm vecinii (alte splaturi) în jurul impactului
            var neighbors = FindObjectsOfType<SplatInfo>()
                .Where(s => s && s.gameObject != splat &&
                            (s.transform.position - hitPt).sqrMagnitude <= overlapRadius * overlapRadius)
                .Select(s => s.color)
                .ToList();

            int comboBonus = 0;
            if (neighbors.Count > 0)
            {
                if (countAllCombos)
                {
                    foreach (var other in neighbors)
                        comboBonus += ScoreColorMix(c, other, comboBaseBonus);
                }
                else
                {
                    comboBonus = neighbors
                        .Select(other => ScoreColorMix(c, other, comboBaseBonus))
                        .DefaultIfEmpty(0)
                        .Max();
                }
            }

            ScoreManager.I?.Add(baseScore + comboBonus);
            tracker.ConsumeReleaseFlag();
        }

        // respawn minge
        StartCoroutine(RespawnBall());
    }

    IEnumerator RespawnBall()
    {
        var r   = GetComponent<Renderer>();
        var col = GetComponent<Collider>();

        if (r)   r.enabled = false;
        if (col) col.enabled = false;
        if (rb)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        yield return new WaitForSeconds(respawnDelay);

        if (respawnPoint)
            transform.SetPositionAndRotation(respawnPoint.position, respawnPoint.rotation);

        if (rb)  rb.isKinematic = false;
        if (col) col.enabled = true;
        if (r)   r.enabled = true;
    }

    // --------- Helper-e pentru bonusul de culori ---------

    // întoarce un bonus (0 dacă nu e combinație relevantă)
    int ScoreColorMix(Color a, Color b, int baseBonus)
    {
        if (!ToPrimaryOrSecondary(a, out var ha)) return 0;
        if (!ToPrimaryOrSecondary(b, out var hb)) return 0;

        // identice -> fără bonus
        if (Mathf.Abs(Mathf.DeltaAngle(ha, hb)) < 15f) return 0;

        // R≈0, G≈120, B≈240 (pe cercul de nuanțe)
        bool rg = (CloseHue(ha, 0f)   && CloseHue(hb, 120f)) || (CloseHue(hb, 0f)   && CloseHue(ha, 120f));
        bool gb = (CloseHue(ha, 120f) && CloseHue(hb, 240f)) || (CloseHue(hb, 120f) && CloseHue(ha, 240f));
        bool br = (CloseHue(ha, 240f) && CloseHue(hb,   0f)) || (CloseHue(hb, 240f) && CloseHue(ha,   0f));

        if (rg || gb || br) return baseBonus; // combinații „primare” -> „secundare”

        // opțional: bonus mic pentru culori complementare (aprox. opuse)
        float sep = Mathf.Abs(Mathf.DeltaAngle(ha, hb));
        if (sep > 140f) return Mathf.RoundToInt(baseBonus * 0.5f);

        return 0;
    }

    // mapează culoarea pe una dintre direcțiile R,Y,G,C,B,M (din 60° în 60°)
    bool ToPrimaryOrSecondary(Color c, out float snappedHue)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        // ignorăm culori foarte desaturate/întunecate
        if (s < 0.35f || v < 0.2f) { snappedHue = 0f; return false; }

        float hueDeg = h * 360f;
        float[] anchors = { 0f, 60f, 120f, 180f, 240f, 300f }; // R, Y, G, C, B, M
        float best = anchors
            .OrderBy(a => Mathf.Abs(Mathf.DeltaAngle(hueDeg, a)))
            .First();

        snappedHue = best;
        return true;
    }

    bool CloseHue(float h, float target, float tol = 25f)
    {
        return Mathf.Abs(Mathf.DeltaAngle(h, target)) <= tol;
    }
}
