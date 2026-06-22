using UnityEngine;

public class LightSwitch : InteractableBase
{
    [Header("Controlled Lights")]
    public Light[] controlledLights;

    [Header("Emissive Material (optional)")]
    public Renderer lampRenderer;
    public int emissiveMaterialIndex;

    private bool lightsOn = true;

    void Awake()
    {
        canInteractMultipleTimes = true;
        interactionHint = "Вимкнути світло";
    }

    protected override void OnInteract()
    {
        lightsOn = !lightsOn;
        interactionHint = lightsOn ? "Вимкнути світло" : "Увімкнути світло";

        foreach (Light l in controlledLights)
        {
            if (l != null) l.enabled = lightsOn;
        }

        UpdateEmissive();
    }

    void UpdateEmissive()
    {
        if (lampRenderer == null) return;

        Material mat = lampRenderer.materials[emissiveMaterialIndex];
        if (lightsOn)
            mat.EnableKeyword("_EMISSION");
        else
            mat.DisableKeyword("_EMISSION");
    }
}
