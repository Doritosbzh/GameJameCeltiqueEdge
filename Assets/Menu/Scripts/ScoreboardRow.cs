using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Une ligne du scoreboard : nom, score, place d'arrivée, bonne position (oui / non).
/// La ligne du joueur local est surlignée.
/// </summary>
public class ScoreboardRow : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Text nameText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text placeText;
    [SerializeField] private Text positionText;

    [Header("Couleurs")]
    [SerializeField] private Color normalColor = new Color(0.42f, 0.42f, 0.45f, 0.85f);
    [SerializeField] private Color highlightColor = new Color(0.09f, 0.42f, 0.7f, 1f);
    [SerializeField] private Color yesColor = new Color(0.35f, 0.9f, 0.45f, 1f);
    [SerializeField] private Color noColor = new Color(1f, 0.35f, 0.35f, 1f);

    public void Set(ScoreEntry entry)
    {
        if (background != null) background.color = entry.isLocalPlayer ? highlightColor : normalColor;
        if (nameText != null) nameText.text = entry.playerName;
        if (scoreText != null) scoreText.text = entry.score.ToString();
        if (placeText != null) placeText.text = Ordinal(entry.finishedPlace);
        if (positionText != null)
        {
            positionText.text = entry.rightPosition ? "YES" : "NO";
            positionText.color = entry.rightPosition ? yesColor : noColor;
        }
    }

    // 1 -> "1st", 2 -> "2nd", 3 -> "3rd", 11 -> "11th"...
    private static string Ordinal(int n)
    {
        if (n <= 0) return "-";
        int mod100 = n % 100;
        if (mod100 >= 11 && mod100 <= 13) return n + "th";
        switch (n % 10)
        {
            case 1: return n + "st";
            case 2: return n + "nd";
            case 3: return n + "rd";
            default: return n + "th";
        }
    }
}
