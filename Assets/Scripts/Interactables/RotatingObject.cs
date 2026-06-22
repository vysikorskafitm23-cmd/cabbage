using UnityEngine;

/// <summary>
/// Безперервна анімація обертання — лопаті млина, флюгер тощо.
/// Також може бути запущена/зупинена через взаємодію (бонус 4 + 5).
/// </summary>
public class RotatingObject : MonoBehaviour
{
    [Header("Rotation")]
    public Vector3 rotationAxis = Vector3.up;
    public float rotationSpeed = 90f;
    public bool startRotating = true;

    [Header("Interactive (optional)")]
    public bool isInteractive;

    private bool rotating;

    void Start()
    {
        rotating = startRotating;
    }

    void Update()
    {
        if (!rotating) return;
        transform.Rotate(rotationAxis.normalized * rotationSpeed * Time.deltaTime);
    }

    public void ToggleRotation()
    {
        rotating = !rotating;
    }
}
