using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A mettre sur un bouton du menu : le texte devient blanc quand le bouton est survolé / sélectionné
/// (la forme rose apparaît alors derrière). La souris déplace la sélection..
/// </summary>
public class MenuItemHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Text label;
    [SerializeField] private Color normalColor = new Color(0.08f, 0.1f, 0.2f, 1f);
    [SerializeField] private Color highlightColor = Color.white;

    private bool selected;

    private void OnEnable() => Refresh();

    // Quand le panneau est caché, Unity n'envoie pas OnDeselect : on remet l'état à zéro
    // pour que le texte ne reste pas blanc (invisible sur le fond blanc) au retour.
    private void OnDisable() { selected = false; Refresh(); }

    // La sélection suit la souris : un seul bouton est surligné à la fois.
    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
    // Quand la souris quitte le bouton, le surlignage s'enlève tout de suite.
    public void OnPointerExit(PointerEventData e)
    {
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == gameObject) es.SetSelectedGameObject(null);
    }
    public void OnSelect(BaseEventData e) { selected = true; Refresh(); }
    public void OnDeselect(BaseEventData e) { selected = false; Refresh(); }

    private void Refresh()
    {
        if (label != null) label.color = selected ? highlightColor : normalColor;
    }
}
