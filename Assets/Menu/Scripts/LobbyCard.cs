using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Carte de sélection du lobby (comme sur la maquette) : la carte sélectionnée "pop" —
/// elle grossit, s'incline et prend le dégradé rose, les autres restent grises et à plat.
/// La sélection suit la souris : sans souris dessus, aucune carte n'est sélectionnée.
/// </summary>
public class LobbyCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image background;
    [SerializeField] private Text label;
    [SerializeField] private Sprite selectedSprite;            // dégradé rose (NetworkButon)
    [SerializeField] private Color selectedColor = Color.white;
    [SerializeField] private Color normalColor = new Color(0.8f, 0.8f, 0.82f, 1f);
    [SerializeField] private Color selectedTextColor = Color.white;
    [SerializeField] private Color normalTextColor = new Color(0.33f, 0.33f, 0.38f, 1f);
    [SerializeField] private float selectedScale = 1.12f;
    [SerializeField] private float selectedRotation = -4f;
    [SerializeField] private float speed = 14f;

    private bool selected;
    private float scale = 1f, rotation;

    private void OnEnable() { selected = false; scale = 1f; rotation = 0f; Apply(); }

    // Même chose quand l'écran lobby est caché : la carte ne doit pas rester "pop" au retour.
    private void OnDisable() { selected = false; }

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
    // Quand la souris quitte la carte, elle n'est plus sélectionnée.
    public void OnPointerExit(PointerEventData e)
    {
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == gameObject) es.SetSelectedGameObject(null);
    }
    public void OnSelect(BaseEventData e) { selected = true; ApplyLook(); }
    public void OnDeselect(BaseEventData e) { selected = false; ApplyLook(); }

    private void Update()
    {
        float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
        scale = Mathf.Lerp(scale, selected ? selectedScale : 1f, t);
        rotation = Mathf.Lerp(rotation, selected ? selectedRotation : 0f, t);
        Apply();
    }

    private void Apply()
    {
        transform.localScale = Vector3.one * scale;
        transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        ApplyLook();
    }

    private void ApplyLook()
    {
        if (background != null)
        {
            background.sprite = selected ? selectedSprite : null;   // null = couleur unie
            background.color = selected ? selectedColor : normalColor;
        }
        if (label != null) label.color = selected ? selectedTextColor : normalTextColor;
    }
}
