using UnityEngine;

/// <summary>
/// Animation "pop up" : à l'ouverture, la carte grossit en fondu (de 85 % à 100 %).
/// A mettre sur la racine du popup avec un CanvasGroup.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class PopupAnimator : MonoBehaviour
{
    [SerializeField] private RectTransform card;
    [SerializeField] private float duration = 0.18f;
    [SerializeField] private float startScale = 0.85f;

    private CanvasGroup group;
    private float time;

    private void OnEnable()
    {
        group = GetComponent<CanvasGroup>();
        time = 0f;
        group.alpha = 0f;
        if (card != null) card.localScale = Vector3.one * startScale;
    }

    private void Update()
    {
        if (time >= duration) return;
        time += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(time / duration);
        k = 1f - (1f - k) * (1f - k);          // ease-out
        group.alpha = k;
        if (card != null) card.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, k);
    }
}
