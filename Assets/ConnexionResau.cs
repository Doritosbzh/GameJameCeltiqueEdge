using System.Net;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;

public class ConnexionReseau : MonoBehaviour
{
    [SerializeField] private GameObject menu;          // le panneau à cacher
    [SerializeField] private InputField champIP;
    [SerializeField] private Button boutonHeberger;
    [SerializeField] private Button boutonRejoindre;

    private const ushort Port = 7777;

    private void Start()
    {
        boutonHeberger.onClick.AddListener(Heberger);
        boutonRejoindre.onClick.AddListener(Rejoindre);
        NetworkManager.Singleton.OnClientDisconnectCallback += QuandDeconnecte;
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= QuandDeconnecte;
    }

    private void Heberger()
    {
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        // "0.0.0.0" : accepte les joueurs venant d'autres PC
        transport.SetConnectionData("127.0.0.1", Port, "0.0.0.0");

        if (NetworkManager.Singleton.StartHost())
            menu.SetActive(false);
        else
            Debug.LogError("Impossible d'héberger (port déjà utilisé ?)");
    }

    private void Rejoindre()
    {
        string ip = champIP.text.Trim();

        if (!IPAddress.TryParse(ip, out _))
        {
            Debug.LogWarning("Adresse IP invalide : " + ip);
            return;
        }

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetConnectionData(ip, Port);

        if (NetworkManager.Singleton.StartClient())
            menu.SetActive(false);
        else
            Debug.LogError("Impossible de démarrer le client");
    }

    // Côté client : connexion échouée ou hôte parti, on réaffiche le menu
    private void QuandDeconnecte(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer && menu != null)
            menu.SetActive(true);
    }
}