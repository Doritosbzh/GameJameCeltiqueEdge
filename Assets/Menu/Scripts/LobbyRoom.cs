using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scène "Lobby" : affiche les joueurs connectés et leur état PRÊT / PAS PRÊT.
/// Chaque joueur clique sur PRÊT de son côté ; l'hôte peut lancer la partie quand tout le monde est prêt.
///
/// Réseau : l'hôte (serveur) garde la liste des joueurs et leur état, et l'envoie à tout le monde
/// avec des "named messages" Netcode (pas besoin de NetworkObject dans la scène).
/// </summary>
public class LobbyRoom : MonoBehaviour
{
    [Header("Emplacements joueurs (même ordre dans les 3 listes)")]
    [SerializeField] private Image[] slotBackgrounds;
    [SerializeField] private Text[] slotNames;
    [SerializeField] private Text[] slotStatus;
    [SerializeField] private Sprite readySprite;                      // dégradé rose quand le joueur est prêt
    [SerializeField] private Color notReadyColor = new Color(0.8f, 0.8f, 0.82f, 1f);
    [SerializeField] private Color emptyColor = new Color(0.25f, 0.25f, 0.28f, 1f);

    [Header("Boutons et textes")]
    [SerializeField] private Text readyButtonText;
    [SerializeField] private Button startButton;                      // visible seulement pour l'hôte
    [SerializeField] private Text addressText;
    [SerializeField] private Text infoText;

    [Header("Joueurs")]
    [SerializeField] private int maxPlayers = 13;

    [Header("Scènes")]
    private string gameSceneName = "Circuit";
    [SerializeField] private string menuSceneName = "Menu";
    [SerializeField] private ushort port = 7777;

    private const string MsgSetReady = "Lobby_SetReady";   // client -> serveur : bool prêt
    private const string MsgRequest = "Lobby_Request";     // client -> serveur : "envoie-moi l'état"
    private const string MsgState = "Lobby_State";         // serveur -> clients : liste des joueurs

    private struct PlayerState { public ulong Id; public bool Ready; }

    private readonly List<PlayerState> players = new List<PlayerState>();   // copie locale (tout le monde)
    private int botCount;                                                    // bots choisis par l'hôte (copie locale)
    private GUIStyle botLabelStyle, botButtonStyle;
    private bool localReady;
    private bool leaving;

    private static NetworkManager NM => NetworkManager.Singleton;
    private static bool Online => NM != null && NM.IsListening;

    // ------------------------------------------------------------------------
    private void Start()
    {
        if (!Online)
        {
            // Scène lancée directement dans l'éditeur, sans passer par le menu
            players.Add(new PlayerState { Id = 0, Ready = false });
            if (addressText != null) addressText.text = "Hors ligne (lance la partie depuis le Menu)";
            Refresh();
            return;
        }

        var msg = NM.CustomMessagingManager;
        NM.OnClientDisconnectCallback += OnClientDisconnected;

        if (NM.IsServer)
        {
            botCount = GameManager.BotCount;
            msg.RegisterNamedMessageHandler(MsgSetReady, OnSetReadyReceived);
            msg.RegisterNamedMessageHandler(MsgRequest, OnRequestReceived);
            NM.OnClientConnectedCallback += OnClientConnected;
            foreach (var id in NM.ConnectedClientsIds) AddPlayer(id);
            if (addressText != null) addressText.text = "Adresse du lobby : " + GetLocalIP() + ":" + port;
            BroadcastState();
        }
        else
        {
            msg.RegisterNamedMessageHandler(MsgState, OnStateReceived);
            if (addressText != null) addressText.text = "Connecté au lobby";
            SendToServer(MsgRequest, w => { });   // l'état a pu partir avant que la scène soit chargée
        }
        Refresh();
    }

    private void OnDestroy()
    {
        if (NM == null) return;
        NM.OnClientDisconnectCallback -= OnClientDisconnected;
        NM.OnClientConnectedCallback -= OnClientConnected;
        var msg = NM.CustomMessagingManager;
        if (msg == null) return;
        msg.UnregisterNamedMessageHandler(MsgSetReady);
        msg.UnregisterNamedMessageHandler(MsgRequest);
        msg.UnregisterNamedMessageHandler(MsgState);
    }

    // --- Boutons ------------------------------------------------------------
    public void ToggleReady()
    {
        localReady = !localReady;
        if (!Online)
        {
            players[0] = new PlayerState { Id = 0, Ready = localReady };
            Refresh();
        }
        else if (NM.IsServer)
        {
            SetReady(NM.LocalClientId, localReady);
        }
        else
        {
            bool value = localReady;
            SendToServer(MsgSetReady, w => w.WriteValueSafe(value));
            Refresh();   // retour visuel immédiat sur le bouton
        }
    }

    public void StartGame()
    {
        if (!Online || !NM.IsServer || !AllReady()) return;
        NM.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
    }

    public void LeaveLobby()
    {
        leaving = true;
        if (NM != null)
        {
            NM.Shutdown();
            // Le NetworkManager survit aux changements de scène : on le détruit,
            // le Menu a déjà le sien.
            Destroy(NM.gameObject);
        }
        SceneManager.LoadScene(menuSceneName);
    }

    // --- Serveur ------------------------------------------------------------
    /// <summary>Hôte : change le nombre de bots (limité par les places libres du lobby).</summary>
    public void SetBotCount(int count)
    {
        if (Online && !NM.IsServer) return;
        botCount = Mathf.Clamp(count, 0, Mathf.Max(0, maxPlayers - players.Count));
        GameManager.BotCount = botCount;
        if (Online) BroadcastState(); else Refresh();
    }

    private void OnClientConnected(ulong id)
    {
        if (players.Count + botCount >= maxPlayers && botCount > 0 && !players.Exists(p => p.Id == id))
            SetBotCount(botCount - 1);   // un vrai joueur prend la place d'un bot
        if (players.Count >= maxPlayers && !players.Exists(p => p.Id == id))
        {
            NM.DisconnectClient(id, "Le lobby est plein (" + maxPlayers + " joueurs max).");
            return;
        }
        AddPlayer(id);
        BroadcastState();
    }

    private void OnClientDisconnected(ulong id)
    {
        if (leaving) return;
        if (NM.IsServer)
        {
            players.RemoveAll(p => p.Id == id);
            BroadcastState();
        }
        else
        {
            // Côté client : l'hôte est parti ou la connexion est perdue -> retour au menu
            LeaveLobby();
        }
    }

    private void OnSetReadyReceived(ulong sender, FastBufferReader reader)
    {
        reader.ReadValueSafe(out bool ready);
        SetReady(sender, ready);
    }

    private void OnRequestReceived(ulong sender, FastBufferReader reader) => BroadcastState();

    private void AddPlayer(ulong id)
    {
        if (players.Exists(p => p.Id == id)) return;
        players.Add(new PlayerState { Id = id, Ready = false });
    }

    private void SetReady(ulong id, bool ready)
    {
        int i = players.FindIndex(p => p.Id == id);
        if (i < 0) return;
        players[i] = new PlayerState { Id = id, Ready = ready };
        BroadcastState();
    }

    private void BroadcastState()
    {
        var targets = new List<ulong>();
        foreach (var id in NM.ConnectedClientsIds)
            if (id != NM.LocalClientId) targets.Add(id);

        if (targets.Count > 0)
        {
            using var writer = new FastBufferWriter(8 + players.Count * 9, Allocator.Temp);
            writer.WriteValueSafe(players.Count);
            foreach (var p in players) { writer.WriteValueSafe(p.Id); writer.WriteValueSafe(p.Ready); }
            writer.WriteValueSafe(botCount);
            NM.CustomMessagingManager.SendNamedMessage(MsgState, targets, writer, NetworkDelivery.ReliableSequenced);
        }
        Refresh();
    }

    // --- Client -------------------------------------------------------------
    private void OnStateReceived(ulong sender, FastBufferReader reader)
    {
        reader.ReadValueSafe(out int count);
        players.Clear();
        for (int i = 0; i < count; i++)
        {
            reader.ReadValueSafe(out ulong id);
            reader.ReadValueSafe(out bool ready);
            players.Add(new PlayerState { Id = id, Ready = ready });
            if (id == NM.LocalClientId) localReady = ready;
        }
        reader.ReadValueSafe(out botCount);
        Refresh();
    }

    private void SendToServer(string name, System.Action<FastBufferWriter> write)
    {
        using var writer = new FastBufferWriter(16, Allocator.Temp);
        write(writer);
        NM.CustomMessagingManager.SendNamedMessage(name, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
    }

    // --- Affichage ----------------------------------------------------------
    private bool AllReady()
    {
        if (players.Count == 0) return false;
        foreach (var p in players) if (!p.Ready) return false;
        return true;
    }

    private void Refresh()
    {
        ulong me = Online ? NM.LocalClientId : 0;
        int readyCount = 0;

        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            bool used = i < players.Count;
            bool ready = used && players[i].Ready;
            if (ready) readyCount++;

            // les bots occupent les emplacements après les joueurs, toujours prêts
            if (!used && i < players.Count + botCount)
            {
                if (slotBackgrounds[i] != null) { slotBackgrounds[i].sprite = readySprite; slotBackgrounds[i].color = Color.white; }
                if (i < slotNames.Length && slotNames[i] != null) { slotNames[i].text = "BOT " + (i - players.Count + 1); slotNames[i].color = Color.white; }
                if (i < slotStatus.Length && slotStatus[i] != null) { slotStatus[i].text = "PRÊT"; slotStatus[i].color = Color.white; }
                continue;
            }

            if (slotBackgrounds[i] != null)
            {
                slotBackgrounds[i].sprite = ready ? readySprite : null;
                slotBackgrounds[i].color = ready ? Color.white : used ? notReadyColor : emptyColor;
            }
            if (i < slotNames.Length && slotNames[i] != null)
            {
                string label = "JOUEUR " + (i + 1);
                if (used && Online && players[i].Id == NetworkManager.ServerClientId) label += " (HÔTE)";
                if (used && players[i].Id == me) label += "\nC'EST TOI";
                slotNames[i].text = used ? label : "EN ATTENTE...";
                slotNames[i].color = ready ? Color.white : used ? new Color(0.2f, 0.2f, 0.25f) : new Color(0.55f, 0.55f, 0.6f);
            }
            if (i < slotStatus.Length && slotStatus[i] != null)
            {
                slotStatus[i].text = used ? (ready ? "PRÊT" : "PAS PRÊT") : "";
                slotStatus[i].color = ready ? Color.white : new Color(0.35f, 0.35f, 0.4f);
            }
        }

        if (readyButtonText != null) readyButtonText.text = localReady ? "ANNULER" : "PRÊT";

        bool isHost = !Online || NM.IsServer;
        if (startButton != null)
        {
            startButton.gameObject.SetActive(isHost);
            startButton.interactable = Online && AllReady();
        }

        if (infoText != null)
        {
            string txt = readyCount + " / " + players.Count + " joueurs prêts" + (botCount > 0 ? "  + " + botCount + " bot(s)" : "") + "  (" + maxPlayers + " max)";
            if (isHost && Online) txt += AllReady() ? "  -  Tout le monde est prêt, lance la partie !" : "  -  En attente des joueurs...";
            else if (Online) txt += AllReady() ? "  -  En attente de l'hôte..." : "";
            infoText.text = txt;
        }
    }

    /// <summary>Réglage du nombre de bots, visible seulement pour l'hôte (pas besoin de modifier la scène).</summary>
    private void OnGUI()
    {
        if (!Online || !NM.IsServer) return;
        float k = Screen.height / 1080f;
        if (botLabelStyle == null)
        {
            botLabelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            botButtonStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        }
        botLabelStyle.fontSize = Mathf.RoundToInt(32 * k);
        botButtonStyle.fontSize = Mathf.RoundToInt(40 * k);

        float h = 70f * k, x = 30f * k, y = Screen.height - h - 30f * k;
        if (GUI.Button(new Rect(x, y, h, h), "-", botButtonStyle)) SetBotCount(botCount - 1);
        GUI.Box(new Rect(x + h + 10f * k, y, 220f * k, h), "BOTS : " + botCount, botLabelStyle);
        if (GUI.Button(new Rect(x + h + 240f * k, y, h, h), "+", botButtonStyle)) SetBotCount(botCount + 1);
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
}
