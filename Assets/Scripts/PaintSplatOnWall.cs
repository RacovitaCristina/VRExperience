using System.Collections;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Renderer))]
public class PaintSplatOnWall : MonoBehaviour
{
    [Header("Refs")]
    public string wallTag = "Wall";        // tag-ul peretelui-țintă
    public Transform wall;                 // opțional: referință la perete (pt. distanță)
    public GameObject splatPrefab;         // prefab-ul "Splat" (Quad + SplatInfo + material transparent)
    public ThrowableTracker tracker;       // script de pe minge care reține poziția la release

    [Header("Scoring")]
    public int pointsPerMeter = 10;        // scor de bază = distanța (m) * factor
    public float overlapRadius = 0.18f;    // rază pentru a detecta alte pete în apropiere
    public int bonusPerDifferentColor = 5; // bonus per culoare diferită atinsă

    [Header("Respawn")]
    public Transform respawnPoint;         // empty în scenă unde reapar mingile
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
        if (!col.collider) return;
        if (!col.collider.CompareTag(wallTag)) return;
        if (splatPrefab == null) return;

        // punct & normală de impact
        var contact   = col.GetContact(0);
        Vector3 hitPt = contact.point;
        Vector3 hitN  = contact.normal;

        // 1) Instanțiem SPLAT la punctul de impact, orientat corect și atașat de perete
        var splat = Instantiate(
            splatPrefab,
            hitPt + hitN * 0.001f,                      // mic offset să evităm z-fighting
            Quaternion.LookRotation(-hitN, Vector3.up)  // perpendicular pe perete
        );
        splat.transform.SetParent(col.transform, true); // atașăm pe peretele lovit

        // randomizare ușoară pentru varietate
        float randScale = Random.Range(0.18f, 0.28f);
        splat.transform.localScale = Vector3.one * randScale;
        splat.transform.Rotate(0, 0, Random.Range(0f, 360f));

        // culoarea mingii -> culoarea petei
        Color c = Color.white;
        if (ballRenderer && ballRenderer.sharedMaterial.HasProperty("_Color"))
        {
            c = ballRenderer.sharedMaterial.color;
            var si = splat.GetComponent<SplatInfo>();
            if (si) si.SetColor(c);
        }

        // (opțional) dacă vrei un tag pentru splats, creează-l în Project Settings > Tags
        // splat.tag = "Splat";

        // 2) Scor: distanță + bonus culori diferite în raza overlapRadius
        if (tracker && tracker.wasReleased)
        {
            float dist = Vector3.Distance(tracker.releasePos,
                            (wall ? wall.position : col.transform.position));
            int baseScore = Mathf.RoundToInt(dist * pointsPerMeter);

            var hits = Physics.OverlapSphere(hitPt, overlapRadius);
            var myColor = c;

            int distinctOtherColors = hits
                .Select(h => h.GetComponent<SplatInfo>())
                .Where(si => si && si.gameObject != splat)
                .Select(si => si.color)
                .Distinct()
                .Count(colr =>
                {
                    Vector4 d = (Vector4)colr - (Vector4)myColor; // Color -> Vector4
                    return d.sqrMagnitude > 0.0001f;              // diferit de culoarea noastră
                });

            int score = baseScore + distinctOtherColors * bonusPerDifferentColor;
            ScoreManager.I?.Add(score);

            tracker.ConsumeReleaseFlag();
        }

        // 3) Dispariție + respawn minge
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
}
