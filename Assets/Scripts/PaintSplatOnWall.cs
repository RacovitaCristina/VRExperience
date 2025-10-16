using System.Collections;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Renderer))]
public class PaintSplatOnWall : MonoBehaviour
{
    // Refs
    public string wallTag = "Wall";
    public Transform wall;                 // pastrat pentru compatibilitate (nu e folosit direct)
    public GameObject splatPrefab;
    public ThrowableTracker tracker;

    // Scoring
    public int pointsPerMeter = 10;
    public float overlapRadius = 0.18f;
    public int comboBaseBonus = 10;
    public bool countAllCombos = false;

    // Respawn
    public Transform respawnPoint;
    public float respawnDelay = 0.1f;

    // Layering (ultimele peste primele)
    static int   sQueue = 3100;            // >= Transparent (3000)
    static float sOffsetStep = 0.0015f;    // pas de departajare intre splaturi (anti z-fight)
    static int   sCount = 0;               // cate splaturi au fost create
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
        if (!col.collider || !splatPrefab) return;
        if (!col.collider.CompareTag(wallTag)) return;

        var contact = col.GetContact(0);
        Vector3 hitPt = contact.point;
        Vector3 hitN  = contact.normal;

        // instantiem splat
        var splat = Instantiate(
            splatPrefab,
            hitPt,
            Quaternion.LookRotation(-hitN, Vector3.up)
        );
        splat.transform.SetParent(col.transform, true);

        // marime + rotire usoara
        float randScale = Random.Range(0.18f, 0.28f);
        splat.transform.localScale = Vector3.one * randScale;
        splat.transform.Rotate(0, 0, Random.Range(0f, 360f));

        // layering: pozitioneaza usor in afara peretelui si creste renderQueue
        float layerOffset = (1 + (sCount % 200)) * sOffsetStep;
        Vector3 finalPos = hitPt + hitN * (0.0035f + layerOffset);
        splat.transform.position = finalPos;

        var rend = splat.GetComponent<Renderer>();
        if (rend)
        {
            sQueue = (sQueue < QUEUE_MAX) ? sQueue + 1 : QUEUE_MIN;
            var m = rend.material; // instanta
            m.renderQueue = sQueue;

            // pentru materiale transparente (URP/HDRP sau Standard)
            if (m.HasProperty("_ZWrite"))  m.SetFloat("_ZWrite", 0f); // depth off pentru transparente
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f); // URP: 1 = Transparent
        }
        sCount++;

        // culoare din minge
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

        // scor: distanta + combinatii culori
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

    // bonus de culoare bazat pe nuanta (hue)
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

    // aproximeaza nuanta la ancore primare/secundare
    bool ToPrimaryOrSecondary(Color c, out float snappedHue)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (s < 0.35f || v < 0.2f) { snappedHue = 0f; return false; }

        float hueDeg = h * 360f;
        float[] anchors = { 0f, 60f, 120f, 180f, 240f, 300f };
        float best = anchors.OrderBy(a => Mathf.Abs(Mathf.DeltaAngle(hueDeg, a))).First();
        snappedHue = best; return true;
    }

    // verifica proximitatea intre doua unghiuri de nuanta
    bool CloseHue(float h, float target, float tol = 25f)
    {
        return Mathf.Abs(Mathf.DeltaAngle(h, target)) <= tol;
    }
}
