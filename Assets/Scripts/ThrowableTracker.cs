using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

[RequireComponent(typeof(XRGrabInteractable)), RequireComponent(typeof(Rigidbody))]
public class ThrowableTracker : MonoBehaviour
{
    XRGrabInteractable grab;
    public Vector3 releasePos { get; private set; }
    public bool wasReleased { get; private set; }

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectExited.AddListener(_ =>
        {
            releasePos = transform.position;
            wasReleased = true;
        });
    }

    public void ConsumeReleaseFlag() { wasReleased = false; }
}
