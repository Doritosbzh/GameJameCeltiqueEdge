using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : NetworkBehaviour
{
    public NetworkVariable<int> startCountdown = new(10);
    public NetworkVariable<bool> isCountingDown = new(false);
    public NetworkVariable<int> finishCountdown = new(10);
    public NetworkList<PlayerData> players = new();

    [SerializeField] private List<SceneAsset> levels = new();

    private Coroutine countdownRoutine;
    private bool gameStarted;
    private int currRang = 0;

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
        currRang++;
        PlayerData newPlayer = new()
        {
            id = id,
            ready = false,
            rang = currRang,
            targetNum = -1,
            points = 0,
        };

        players.Add(newPlayer);
       // CheckAllReady();
    }

    private void OnLeaveGame(ulong id)
    {
        for (int i = 0; i < players.Count; i++)
            if (players[i].id == id)
                players.RemoveAt(i);
        //CheckAllReady();
    }

/*    public void SetReady(bool isReady)
    {
        IsReadyServerRpc(isReady);
    }*/

  /*  [Rpc(SendTo.Server)]
    private void IsReadyServerRpc(bool isReaddy, RpcParams rpcParams = default)
    {
        if (gameStarted) return;

        for (int i = 0; i < players.Count; i++)
        {
            if (players[i].id == rpcParams.Receive.SenderClientId)
            {
                PlayerData p = players[i];
                p.ready = isReaddy;
                players[i] = p;
            }
        }

        CheckAllReady();
    }*/

/*    private void CheckAllReady()
    {
        if (gameStarted) return;

        bool canStart = players.Count >= 2;
        for (int i = 0; i < players.Count; i++)
            if (!players[i].ready)
                canStart = false;

        if (canStart && countdownRoutine == null)
        {
            countdownRoutine = StartCoroutine(StartCountdown());
        }
        else if (!canStart && countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
            isCountingDown.Value = false;
            startCountdown.Value = 10;
        }
    }

    private IEnumerator StartCountdown()
    {
        startCountdown.Value = 10;
        isCountingDown.Value = true;

        while (startCountdown.Value > 0)
        {
            yield return new WaitForSeconds(1f);
            startCountdown.Value--;
        }

        gameStarted = true;
        countdownRoutine = null;
        isCountingDown.Value = false;
        LoadLevel();
    }*/

/*    private void LoadLevel()
    {
        NetworkManager.SceneManager.LoadScene("DemoTest", LoadSceneMode.Single);
    }*/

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
}
