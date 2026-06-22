using UnityEngine;

public abstract class InteractableBase : MonoBehaviour
{
    [Header("Interaction")]
    public string interactionHint = "Взаємодіяти";
    public bool canInteractMultipleTimes = true;

    protected bool hasBeenInteracted;

    public virtual bool IsInteractable()
    {
        if (!canInteractMultipleTimes && hasBeenInteracted) return false;
        return true;
    }

    public virtual void Interact()
    {
        if (!IsInteractable()) return;
        hasBeenInteracted = true;
        OnInteract();
    }

    protected abstract void OnInteract();
}
