using System.Collections;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    [Header("Visual")]
    public float bobHeight = 0.15f;
    public float bobSpeed = 2f;
    public float rotateSpeed = 90f;

    [Header("Collect Effect")]
    public float collectAnimDuration = 0.25f;

    private Vector3 startPos;
    private bool collected;

    void Awake()
    {
        GameManager.Register(this);
    }

    void OnDestroy()
    {
        GameManager.Unregister(this);
    }

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        if (collected) return;

        float newY = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(startPos.x, newY, startPos.z);
        transform.Rotate(Vector3.up * rotateSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (!other.CompareTag("Player")) return;

        collected = true;
        GameManager.Instance?.CollectItem();
        StartCoroutine(CollectAnimation());
    }

    IEnumerator CollectAnimation()
    {
        float elapsed = 0f;
        Vector3 originalScale = transform.localScale;

        while (elapsed < collectAnimDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / collectAnimDuration;
            transform.localScale = Vector3.Lerp(originalScale, Vector3.zero, t);
            yield return null;
        }

        Destroy(gameObject);
    }
}
