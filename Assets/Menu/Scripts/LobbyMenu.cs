using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Écran "Lobby" du menu : créer un lobby (héberger) ou en rejoindre un avec une adresse IP.
/// A mettre sur un objet toujours actif (ex: le Canvas). Nécessite un NetworkManager + UnityTransport dans la scène.
/// </summary>
public class LobbyMenu : MonoBehaviour
{
    [Header("Panneaux")]
    [SerializeField] private GameObject mainMenuPanel;   // le panneau de gauche (JOUER / OPTIONS / QUITTER)
    [SerializeField] private GameObject lobbyPanel;      // l'écran lobby

    [Header("Cartes de sélection")]
    [SerializeField] private GameObject createCard;
    [SerializeField] private GameObject joinCard;

    [Header("Popup Rejoindre")]
    [SerializeField] private GameObject joinPopup;
    [SerializeField] private InputField ipField;
    [SerializeField] private Text statusText;            // message d'état en bas de l'écran
    [SerializeField] private ushort port = 7777;
    [SerializeField] private string lobbySceneName = "Lobby";   // scène chargée quand le lobby est créé

    private bool leaving;   // vrai quand c'est nous qui fermons la connexion (RETOUR)

    private const string DefaultMessage = "Crée un lobby puis donne ton adresse IP à tes amis, ou rejoins le lobby d'un ami.";

    private void Start()
    {
        if (lobbyPanel != null) lobbyPanel.SetActive(false);
        if (joinPopup != null) joinPopup.SetActive(false);

        // Entrée dans le champ IP = cliquer sur REJOINDRE
        if (ipField != null) ipField.onSubmit.AddListener(_ => JoinLobby());

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback += OnDisconnected;

        // Avertit tout de suite si une référence a sauté (ex: scène sauvegardée avant la compilation)
        if (joinPopup == null || ipField == null)
            Debug.LogWarning("LobbyMenu : Join Popup ou Ip Field n'est pas assigné dans l'Inspector.", this);
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnDisconnected;
    }

    // Côté client : connexion refusée / impossible (mauvaise IP, hôte absent...)
    private void OnDisconnected(ulong clientId)
    {
        var nm = NetworkManager.Singleton;
        if (leaving || nm == null || nm.IsServer) return;
        // Raison envoyée par l'hôte (ex: lobby plein), sinon message générique
        SetStatus(!string.IsNullOrEmpty(nm.DisconnectReason)
            ? nm.DisconnectReason
            : "Connexion impossible. Vérifie l'adresse IP et que le lobby est bien créé.");
    }

    private void Update()
    {
        // Echap ferme le popup, ou revient au menu
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (joinPopup != null && joinPopup.activeSelf) CloseJoinPopup();
        else if (lobbyPanel != null && lobbyPanel.activeSelf) Back();
    }

    // --- Navigation ---------------------------------------------------------
    public void ShowLobby()
    {
        ClearSelection();      // avant de cacher le menu, sinon JOUER garde son état "sélectionné"
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(true);
        leaving = false;
        SetStatus(DefaultMessage);
    }

    public void OpenJoinPopup()
    {
        if (joinPopup == null)
        {
            SetStatus("Popup Rejoindre non assigné sur LobbyMenu (Inspector du Canvas).");
            return;
        }
        joinPopup.SetActive(true);
        if (ipField != null)
        {
            Select(ipField.gameObject);
            ipField.ActivateInputField();
        }
    }

    public void CloseJoinPopup()
    {
        if (joinPopup != null) joinPopup.SetActive(false);
        ClearSelection();
    }

    private static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private static void Select(GameObject go)
    {
        if (go != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
    }

    public void Back()
    {
        ClearSelection();
        // On quitte l'écran lobby : on ferme le lobby créé / la connexion en cours
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            leaving = true;
            NetworkManager.Singleton.Shutdown();
        }
        if (joinPopup != null) joinPopup.SetActive(false);
        if (lobbyPanel != null) lobbyPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // --- Réseau -------------------------------------------------------------
    public void CreateLobby()
    {
        if (!TryGetTransport(out var transport)) return;
        if (NetworkManager.Singleton.IsListening)
        {
            SetStatus(NetworkManager.Singleton.IsHost
                ? "Lobby déjà créé. Adresse : " + GetLocalIP() + ":" + port
                : "Tu es déjà connecté à un lobby.");
            return;
        }

        // "0.0.0.0" : accepte les joueurs venant d'autres PC
        transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
        if (NetworkManager.Singleton.StartHost())
        {
            SetStatus("Lobby créé. Adresse : " + GetLocalIP() + ":" + port);
            // L'hôte part dans la scène Lobby ; les joueurs qui rejoignent y sont envoyés automatiquement.
            if (NetworkManager.Singleton.SceneManager != null)
                NetworkManager.Singleton.SceneManager.LoadScene(lobbySceneName, LoadSceneMode.Single);
            else
                SetStatus("Lobby créé, mais la gestion des scènes est désactivée sur le NetworkManager.");
        }
        else
            SetStatus("Impossible de créer le lobby (port déjà utilisé ?)");
    }

    public void JoinLobby()
    {
        string ip = ipField != null ? ipField.text.Trim() : "";
        if (!IPAddress.TryParse(ip, out _))
        {
            SetStatus("Adresse IP invalide : \"" + ip + "\"");
            return;
        }
        if (!TryGetTransport(out var transport)) return;
        if (NetworkManager.Singleton.IsListening)
        {
            SetStatus("Déjà dans un lobby. Fais RETOUR pour le quitter avant d'en rejoindre un autre.");
            return;
        }

        transport.SetConnectionData(ip, port);
        if (NetworkManager.Singleton.StartClient())
        {
            SetStatus("Connexion à " + ip + "...");
            CloseJoinPopup();
        }
        else
            SetStatus("Impossible de démarrer la connexion.");
    }

    private bool TryGetTransport(out UnityTransport transport)
    {
        transport = null;
        if (NetworkManager.Singleton == null)
        {
            SetStatus("Aucun NetworkManager dans la scène (ajoute-en un avec UnityTransport).");
            return false;
        }
        transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport == null)
        {
            SetStatus("Le NetworkManager n'a pas de composant UnityTransport.");
            return false;
        }
        return true;
    }

    private static string GetLocalIP()
    {
        try
        {
            foreach (var addr in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                if (addr.AddressFamily == AddressFamily.InterNetwork) return addr.ToString();
        }
        catch { }
        return "127.0.0.1";
    }

    private void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        Debug.Log("[Lobby] " + msg);
    }
}
