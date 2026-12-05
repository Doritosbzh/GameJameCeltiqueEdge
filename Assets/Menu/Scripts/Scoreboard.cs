using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Données d'un joueur pour le scoreboard.</summary>
[System.Serializable]
public struct ScoreEntry
{
    public string playerName;
    public int score;
    public int finishedPlace;     // place d'arrivée (1 = premier)
    public bool rightPosition;    // le joueur a-t-il fini à la bonne position ?
    public bool isLocalPlayer;    // ligne surlignée
}

/// <summary>
/// Scoreboard de fin de partie (prefab Canvas).
/// Appelle Show(liste) pour remplir le tableau ; boutons REPLAY et QUIT TO MENU.
/// </summary>
public class Scoreboard : MonoBehaviour
{
    [Header("Lignes")]
    [SerializeField] private RectTransform rowsContainer;
    [SerializeField] private ScoreboardRow rowTemplate;       // ligne modèle (désactivée), clonée pour chaque joueur
    [SerializeField] private float rowHeight = 46f;
    [SerializeField] private float rowSpacing = 6f;
    [SerializeField] private bool sortByPlace = true;

    [Header("Boutons")]
    [SerializeField] private Button replayButton;
    [SerializeField] private string replaySceneName = "";    // vide = recharge la scène actuelle
    [SerializeField] private string menuSceneName = "Menu";

    [Header("Test")]
    [SerializeField] private bool showDemoDataOnStart = true; // remplit avec des faux joueurs si personne n'a appelé Show()

    private readonly List<ScoreboardRow> rows = new List<ScoreboardRow>();
    private bool filled;

    private static NetworkManager NM => NetworkManager.Singleton;
    private static bool Online => NM != null && NM.IsListening;

    private void Awake()
    {
        if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);

        // Le prefab doit être cliquable même si la scène n'a pas d'EventSystem
        if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private void Start()
    {
        // En réseau, seul l'hôte peut relancer la partie
        if (replayButton != null) replayButton.interactable = !Online || NM.IsServer;

        if (!filled && showDemoDataOnStart) Show(DemoData());
    }

    /// <summary>Remplit le scoreboard (remplace les lignes existantes).</summary>
    public void Show(IList<ScoreEntry> entries)
    {
        filled = true;
        var list = new List<ScoreEntry>(entries);
        if (sortByPlace) list.Sort((a, b) => Place(a).CompareTo(Place(b)));

        foreach (var r in rows) if (r != null) Destroy(r.gameObject);
        rows.Clear();
        if (rowTemplate == null || rowsContainer == null) return;

        for (int i = 0; i < list.Count; i++)
        {
            var row = Instantiate(rowTemplate, rowsContainer);
            row.gameObject.name = "Row_" + (i + 1);
            row.gameObject.SetActive(true);
            var rt = (RectTransform)row.transform;
            rt.anchoredPosition = new Vector2(0f, -i * (rowHeight + rowSpacing));
            row.Set(list[i]);
            rows.Add(row);
        }
    }

    private static int Place(ScoreEntry e) => e.finishedPlace <= 0 ? int.MaxValue : e.finishedPlace;

    // --- Boutons ------------------------------------------------------------
    public void Replay()
    {
        string scene = string.IsNullOrEmpty(replaySceneName) ? SceneManager.GetActiveScene().name : replaySceneName;
        if (Online)
        {
            if (NM.IsServer) NM.SceneManager.LoadScene(scene, LoadSceneMode.Single);   // tout le monde suit
            return;
        }
        SceneManager.LoadScene(scene);
    }

    public void QuitToMenu()
    {
        if (NM != null)
        {
            NM.Shutdown();
            Destroy(NM.gameObject);   // le Menu a son propre NetworkManager
        }
        SceneManager.LoadScene(menuSceneName);
    }

    // --- Données de test ----------------------------------------------------
    private static List<ScoreEntry> DemoData() => new List<ScoreEntry>
    {
        new ScoreEntry { playerName = "Rizaka",    score = 161, finishedPlace = 1, rightPosition = true },
        new ScoreEntry { playerName = "MrDerpy97", score = 116, finishedPlace = 2, rightPosition = true },
        new ScoreEntry { playerName = "You",       score = 72,  finishedPlace = 3, rightPosition = false, isLocalPlayer = true },
        new ScoreEntry { playerName = "VGray8",    score = 46,  finishedPlace = 4, rightPosition = true },
        new ScoreEntry { playerName = "godheit",   score = 25,  finishedPlace = 5, rightPosition = false },
        new ScoreEntry { playerName = "antonia",   score = 22,  finishedPlace = 6, rightPosition = false },
    };
}
