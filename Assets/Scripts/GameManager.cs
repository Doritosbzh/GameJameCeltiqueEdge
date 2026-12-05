using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : NetworkBehaviour
{
    public NetworkVariable<int> startCountdown = new(10);
    public NetworkVariable<bool> isCountingDown = new(false);
    public NetworkList<PlayerData> players = new();

    [SerializeField] private List<SceneAsset> levels = new();

    public static GameManager instance;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    public override void OnNetworkSpawn()
    {
        DontDestroyOnLoad(gameObject);

        if (!IsServer) return;

        NetworkManager.Singleton.OnClientConnectedCallback += OnJoinGame;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnLeaveGame;
        NetworkManager.SceneManager.OnLoadEventCompleted += OnSwitchScene;

        foreach (ulong id in NetworkManager.ConnectedClientsIds)
            OnJoinGame(id);
    }

    public override void OnNetworkDespawn()
    {
        NetworkManager.Singleton.OnClientConnectedCallback -= OnJoinGame;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnLeaveGame;
    }

    private void OnJoinGame(ulong id)
    {
        PlayerData newPlayer = new()
        {
            id = id,
            ready = false,
            rang = -1,
            targetNum = -1,
            score = 0,
        };

        players.Add(newPlayer);
    }

    private void OnLeaveGame(ulong id)
    {
        for (int i = 0; i < players.Count; i++)
            if (players[i].id == id)
                players.RemoveAt(i);
    }

    private void OnSwitchScene(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (!levels.Exists(e => e.name == sceneName)) return;
        PlacePlayerRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlacePlayerRpc()
    {
        CircuitManager.instance.SetSpawn();
    }

    public void PlayerFinished(ulong id, int rang)
    {
        if (!IsServer) return;

        for (int i = 0; i < players.Count; i++)
        {
            if (players[i].id != id) continue;

            PlayerData pData = players[i];
            if (pData.rang > 0) return;

            pData.rang = rang;
            pData.score += ComputePoints(rang, pData.targetNum, players.Count);
            players[i] = pData;
            return;
        }
    }

    private int ValidPlaces(int playerCount)
    {
        if (playerCount >= 6)
            return playerCount - 3;

        if (playerCount >= 4)
            return 3;

        return 1;
    }

    private int ComputePoints(int rang, int target, int playerCount)
    {
        if (rang < 1 || target < 1) return 0;
        if (rang > ValidPlaces(playerCount)) return 0;
        if (rang - target > 3) return 0;

        float smallest = Mathf.Min(rang, target);
        float biggest = Mathf.Max(rang, target);

        return Mathf.FloorToInt(15f * smallest / biggest + 0.5f);
    }
}
