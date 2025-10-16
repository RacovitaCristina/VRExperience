using System.Collections;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Renderer))]
public class PaintSplatOnWall : MonoBehaviour
{
    [Header("Refs")]
    public string wallTag = "Wall";
    public Transform wall;
    public GameObject splatPrefab;
    public ThrowableTracker tracker;

    [Header("Scoring")]
    public int pointsPerMeter = 10;
    public float overlapRadius = 0.18f;
    public int comboBaseBonus = 10;
    public bool countAllCombos = false;

    [Header("Respawn")]
    public Transform respawnPoint;
    public float respawnDelay = 0.1f;

    // --- LAYERING: ultimele peste primele ---
    // fiecare splat nou -> queue mai mare + offset mai mare
    static int   sQueue = 3100;           // ≥ Transparent (3000)
    static float sOffsetStep = 0.0015f;   // pas de distanțare între splaturi
    static int   sCount = 0;              // număr splaturi create
    const int    QUEUE_MIN = 3100, QUEUE_MAX = 3490;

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

        var contact = col.GetContact(0);
        Vector3 hitPt = contact.point;
        Vector3 hitN  = contact.normal;

        // instanțiem splat
        var splat = Instantiate(
            splatPrefab,
            hitPt, // poziția finală o setăm mai jos, după layering
            Quaternion.LookRotation(-hitN, Vector3.up)
        );
        splat.transform.SetParent(col.transform, true);

        // mărime & rotire ușoară
        float randScale = Random.Range(0.18f, 0.28f);
        splat.transform.localScale = Vector3.one * randScale;
        splat.transform.Rotate(0, 0, Random.Range(0f, 360f));

        // === LAYERING: pune splat-ul "deasupra" celor vechi ===
        float layerOffset = (1 + (sCount % 200)) * sOffsetStep;  // crește treptat; reset safe după 200
        Vector3 finalPos = hitPt + hitN * (0.0035f + layerOffset); // 0.0035 anti z-fight + stratul curent
        splat.transform.position = finalPos;

        var rend = splat.GetComponent<Renderer>();
        if (rend)
        {
            // crește renderQueue (ultimul randat = deasupra la transparențe)
            sQueue = (sQueue < QUEUE_MAX) ? sQueue + 1 : QUEUE_MIN;
            var m = rend.material; // instanță
            m.renderQueue = sQueue;

            // Ajută dacă materialul e transparent (URP/HDRP sau Standard):
            if (m.HasProperty("_ZWrite"))  m.SetFloat("_ZWrite", 0f); // nu mai scrie în depth → evită tăierea reciprocă
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // URP: 1=Transparent
        }
        sCount++;

        // === Culoare din minge ===
        Color c = Color.white;
        if (ballRenderer)
        {
            var mBall = ballRenderer.material;
            if      (mBall.HasProperty("_BaseColor")) c = mBall.GetColor("_BaseColor");
            else if (mBall.HasProperty("_Color"))     c = mBall.GetColor("_Color");
            else                                      c = mBall.color;
        }
        var si = splat.GetComponent<SplatInfo>();
        if (si) si.SetColor(c);

        // === Scor: distanță + combinații culori ===
        if (tracker && tracker.wasReleased)
        {
            float dist = Vector3.Distance(tracker.releasePos, hitPt);
            int baseScore = Mathf.RoundToInt(dist * pointsPerMeter);

            var neighbors = FindObjectsOfType<SplatInfo>()
                .Where(s => s && s.gameObject != splat &&
                            (s.transform.position - hitPt).sqrMagnitude <= overlapRadius * overlapRadius)
                .Select(s => s.color)
                .ToList();

            int comboBonus = 0;
            if (neighbors.Count > 0)
            {
                if (countAllCombos)
                    foreach (var other in neighbors) comboBonus += ScoreColorMix(c, other, comboBaseBonus);
                else
                    comboBonus = neighbors.Select(other => ScoreColorMix(c, other, comboBaseBonus))
                                          .DefaultIfEmpty(0).Max();
            }

           ScoreManager.instance?.AddScore(baseScore + comboBonus);

            tracker.ConsumeReleaseFlag();
        }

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

    // --------- Bonus culori ---------
    int ScoreColorMix(Color a, Color b, int baseBonus)
    {
        if (!ToPrimaryOrSecondary(a, out var ha)) return 0;
        if (!ToPrimaryOrSecondary(b, out var hb)) return 0;
        if (Mathf.Abs(Mathf.DeltaAngle(ha, hb)) < 15f) return 0;

        bool rg = (CloseHue(ha, 0f)   && CloseHue(hb, 120f)) || (CloseHue(hb, 0f)   && CloseHue(ha, 120f));
        bool gb = (CloseHue(ha, 120f) && CloseHue(hb, 240f)) || (CloseHue(hb, 120f) && CloseHue(ha, 240f));
        bool br = (CloseHue(ha, 240f) && CloseHue(hb,   0f)) || (CloseHue(hb, 240f) && CloseHue(ha,   0f));
        if (rg || gb || br) return baseBonus;

        float sep = Mathf.Abs(Mathf.DeltaAngle(ha, hb));
        if (sep > 140f) return Mathf.RoundToInt(baseBonus * 0.5f);
        return 0;
    }

    bool ToPrimaryOrSecondary(Color c, out float snappedHue)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (s < 0.35f || v < 0.2f) { snappedHue = 0f; return false; }

        float hueDeg = h * 360f;
        float[] anchors = { 0f, 60f, 120f, 180f, 240f, 300f };
        float best = anchors.OrderBy(a => Mathf.Abs(Mathf.DeltaAngle(hueDeg, a))).First();
        snappedHue = best; return true;
    }

    bool CloseHue(float h, float target, float tol = 25f)
    {
        return Mathf.Abs(Mathf.DeltaAngle(h, target)) <= tol;
    }
}