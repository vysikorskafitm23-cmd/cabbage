using System.Collections;
using UnityEngine;

public class DoorController : InteractableBase
{
    [Header("Door Settings")]
    public float openAngle = 90f;
    public float animationDuration = 0.5f;
    public AnimationCurve openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Hinge")]
    [Tooltip("Pivot object that rotates. If null, this transform is used.")]
    public Transform hingePivot;

    private bool isOpen;
    private bool isAnimating;
    private Quaternion closedRotation;
    private Quaternion openRotation;

    void Awake()
    {
        canInteractMultipleTimes = true;

        Transform pivot = hingePivot != null ? hingePivot : transform;
        closedRotation = pivot.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);

        interactionHint = "Відчинити двері";
    }

    protected override void OnInteract()
    {
        if (isAnimating) return;

        isOpen = !isOpen;
        interactionHint = isOpen ? "Зачинити двері" : "Відчинити двері";
        StartCoroutine(AnimateDoor(isOpen));
    }

    IEnumerator AnimateDoor(bool opening)
    {
        isAnimating = true;

        Transform pivot = hingePivot != null ? hingePivot : transform;
        Quaternion from = opening ? closedRotation : openRotation;
        Quaternion to = opening ? openRotation : closedRotation;

        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = openCurve.Evaluate(elapsed / animationDuration);
            pivot.localRotation = Quaternion.Lerp(from, to, t);
            yield return null;
        }

        pivot.localRotation = to;
        isAnimating = false;
    }
}
