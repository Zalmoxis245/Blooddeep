using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float hoverScale = 1.1f, speed = 12f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hoverSound, clickSound;

    private Vector3 originalScale, targetScale;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * speed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = originalScale * hoverScale;
        if (audioSource != null && hoverSound != null) audioSource.PlayOneShot(hoverSound);
        
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (audioSource != null && clickSound != null) audioSource.PlayOneShot(clickSound);
    }


    private void OnDisable()
    {
        transform.localScale = originalScale;
        targetScale = originalScale;
    }
}
