using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class HandAnimationController : MonoBehaviour
{
    public Animator handAnimator;
    public InputActionProperty gripAction;
    public XRRayInteractor rayInteractor;
    public float gripThreshold = 0.5f;

    void Update()
    {
        if (handAnimator == null)
            return;

       
        float gripValue = gripAction.action != null ? gripAction.action.ReadValue<float>() : 0f;
        bool isGrabbing = gripValue > gripThreshold;

        
        bool isRayValid = false;
        if (rayInteractor != null && rayInteractor.TryGetHitInfo(out Vector3 _, out Vector3 _, out int _, out bool isValidTarget))
        {
            isRayValid = isValidTarget;
        }

        
        bool isTriggering = !isGrabbing && isRayValid;

       
        handAnimator.SetBool("IsGrabber", isGrabbing);
        handAnimator.SetBool("IsTrigger", isTriggering);
    }
}
