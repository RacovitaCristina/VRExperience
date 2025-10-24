using UnityEngine;
using UnityEngine.InputSystem;

public class HandAnimatorController : MonoBehaviour
{
    public Animator animator;
    public InputActionProperty gripAction;

    void OnEnable()
    {
        if (gripAction.action != null && !gripAction.action.enabled)
            gripAction.action.Enable();
    }

    void OnDisable()
    {
        if (gripAction.action != null && gripAction.action.enabled)
            gripAction.action.Disable();
    }

    void Update()
    {
        float gripValue = gripAction.action != null ? gripAction.action.ReadValue<float>() : 0f;
        animator.SetFloat("Grip", gripValue); // Parametrul din Animator TREBUIE să fie "Grip"
    }
}
