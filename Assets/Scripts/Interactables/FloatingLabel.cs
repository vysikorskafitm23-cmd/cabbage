using UnityEngine;

/// <summary>
/// Ефект легкого гойдання для storytelling props (бонус 6).
/// </summary>
public class FloatingLabel : MonoBehaviour
{
    public float amplitude = 0.05f;
    public float frequency = 1.2f;
    public float rotationAmount = 5f;

    private Vector3 startPos;
    private Quaternion startRot;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
    }

    void Update()
    {
        float wave = Mathf.Sin(Time.time * frequency);
        transform.localPosition = startPos + Vector3.up * (wave * amplitude);
        transform.localRotation = startRot * Quaternion.Euler(0f, 0f, wave * rotationAmount);
    }
}
