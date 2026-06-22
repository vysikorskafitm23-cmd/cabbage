using UnityEngine;

public class InteractionSystem : MonoBehaviour
{
    [Header("Interaction Settings")]
    public float interactionDistance = 3f;
    public LayerMask interactionLayer;
    public Transform cameraTransform;

    private InteractableBase currentTarget;
    private UIManager uiManager;

    void Start()
    {
        uiManager = FindAnyObjectByType<UIManager>();
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameActive()) return;

        DetectInteractable();

        if (Input.GetKeyDown(KeyCode.E) && currentTarget != null)
            currentTarget.Interact();
    }

    void DetectInteractable()
    {
        if (cameraTransform == null) return;

        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionLayer))
        {
            InteractableBase interactable = hit.collider.GetComponentInParent<InteractableBase>();

            if (interactable != null && interactable.IsInteractable())
            {
                if (interactable != currentTarget)
                {
                    currentTarget = interactable;
                    uiManager?.ShowInteractionPrompt($"[E] {currentTarget.interactionHint}");
                }
                return;
            }
        }

        if (currentTarget != null)
        {
            currentTarget = null;
            uiManager?.HideInteractionPrompt();
        }
    }
}
