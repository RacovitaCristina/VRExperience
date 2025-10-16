using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class ThrowableTracker : MonoBehaviour
{
    // componenta care gestioneaza prinderea si eliberarea obiectului
    private XRGrabInteractable grab;

    // pozitia unde s-a eliberat obiectul
    public Vector3 releasePos;   // camp normal, vizibil in inspector

    // marcam daca obiectul a fost eliberat
    public bool wasReleased;     // camp normal, vizibil in inspector

    void Awake()
    {
        // cautam componenta XRGrabInteractable atasata acestui obiect
        grab = GetComponent<XRGrabInteractable>();

        // daca am gasit-o, ne bagam la evenimentul de eliberare
        if (grab != null)
        {
            grab.selectExited.AddListener(OnReleased);
        }
    }

    // se apeleaza automat cand obiectul este eliberat din mana
    private void OnReleased(SelectExitEventArgs args)
    {
        releasePos = transform.position; // salvam locul unde a fost lasat
        wasReleased = true;              // marcam ca a fost eliberat
    }

    // alt cod (ex: PaintSplatOnWall) consuma acest flag dupa ce l-a folosit
    public void ConsumeReleaseFlag()
    {
        wasReleased = false;
    }
}
