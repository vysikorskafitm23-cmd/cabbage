using UnityEngine;

/// <summary>
/// Інтерактивний об'єкт, що обертається після натискання E (бонус 5).
/// </summary>
public class RotatingInteractable : InteractableBase
{
    [Header("Rotation")]
    public Vector3 rotationAxis = Vector3.up;
    public float rotationSpeed = 120f;

    private bool rotating;

    void Awake()
    {
        interactionHint = "Запустити механізм";
        canInteractMultipleTimes = true;
    }

    protected override void OnInteract()
    {
        rotating = !rotating;
        interactionHint = rotating ? "Зупинити механізм" : "Запустити механізм";
    }

    void Update()
    {
        if (!rotating) return;
        transform.Rotate(rotationAxis.normalized * rotationSpeed * Time.deltaTime);
    }
}
