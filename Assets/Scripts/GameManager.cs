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

    [Header("Course : cartes et score")]
    public int totalLaps = 3;
    [Tooltip("Points gagnés par seconde passée en 1ère position")]
    public float leadPointsPerSecond = 10f;
    [Tooltip("Multiplicateur du score si le joueur finit à la place indiquée par sa carte")]
    public int rightPlaceMultiplier = 3;
    [Tooltip("Points d'arrivée : (nbJoueurs - place) x cette valeur. 0 = seulement le temps en tête")]
    public int finishPointsPerPlace = 20;
    [Tooltip("Nombre de cartes différentes (1 à N) dans la pioche")]
    public int cardCount = 10;
    [Tooltip("Secondes laissées aux autres après l'arrivée du premier")]
    public float finishGraceSeconds = 45f;
    [Tooltip("Anti-AFK : secondes max pour atteindre le prochain checkpoint, sinon le joueur est éliminé (0 point)")]
    public float checkpointTimeout = 30f;

    /// <summary>Nombre de bots ajoutés par l'hôte (réglé dans le lobby).</summary>
    public static int BotCount;
    /// <summary>Les bots ont des ids à partir d'ici : jamais en conflit avec un id de client.</summary>
    public const ulong BotIdBase = ulong.MaxValue - 1000;
    public static bool IsBotId(ulong id) => id >= BotIdBase;

    /// <summary>0 = aucune course, 1 = pioche des cartes, 2 = décompte, 3 = course, 4 = terminée</summary>
    public NetworkVariable<int> racePhase = new(0);
    public NetworkVariable<int> raceCountdown = new(0);
    public NetworkVariable<float> raceTime = new(0f);

    public const int PhaseNone = 0, PhaseDraw = 1, PhaseCountdown = 2, PhaseRacing = 3, PhaseFinished = 4;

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
        bool isLevel = FindAnyObjectByType<CircuitManager>() != null;
        if (!isLevel) return;
        PlacePlayerRpc();
        SetupBots();

        if (raceRoutine != null) StopCoroutine(raceRoutine);
        raceRoutine = StartCoroutine(RaceRoutine());
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void PlacePlayerRpc()
    {
        if (CircuitManager.instance != null) CircuitManager.instance.SetSpawn();
    }

    // ====================================================================================
    //  BOTS (serveur) : ajoutés à la liste des joueurs et spawnés à chaque chargement du circuit
    // ====================================================================================
    private void SetupBots()
    {
        // on retire les bots de la course précédente (Replay recharge la scène)
        for (int i = players.Count - 1; i >= 0; i--)
            if (players[i].isBot) players.RemoveAt(i);

        CircuitManager cm = CircuitManager.instance;
        if (cm == null || cm.CarPrefab == null) return;

        int humans = players.Count;
        int maxRang = 0;
        for (int i = 0; i < players.Count; i++) maxRang = Mathf.Max(maxRang, players[i].rang);
        int count = Mathf.Clamp(BotCount, 0, Mathf.Max(0, cm.SpawnCount - humans));

        for (int b = 0; b < count; b++)
        {
            ulong id = BotIdBase + (ulong)b;
            int rang = maxRang + b + 1;
            players.Add(new PlayerData { id = id, isBot = true, ready = true, rang = rang, targetNum = -1 });

            Transform spawn = cm.GetSpawn(rang);
            NetworkObject car = Instantiate(cm.CarPrefab, spawn.position, spawn.rotation);
            car.GetComponent<Player>().ConfigureAsBot(id);
            car.Spawn(true);
            car.SetOwnershipLock(true);   // l'hôte garde ses bots (pas de redistribution aux clients)
        }
    }

    /// <summary>Données d'un joueur ou d'un bot dans la liste.</summary>
    public bool TryGetData(ulong id, out PlayerData data)
    {
        for (int i = 0; i < players.Count; i++)
            if (players[i].id == id) { data = players[i]; return true; }
        data = default;
        return false;
    }

    // ====================================================================================
    //  COURSE (serveur uniquement) : pioche -> décompte -> course -> scores
    // ====================================================================================
    private Coroutine raceRoutine;
    private readonly Dictionary<ulong, float> leadTime = new();
    private readonly Dictionary<ulong, ulong> lastNextCp = new();   // anti-AFK : dernier checkpoint visé connu
    private int finishedCount;
    private float firstFinishAt = -1f;

    public static int DistinctCardsFor(int playerCount)
    {
        // 13 joueurs -> 6 cartes différentes : des joueurs visent forcément la même place
        if (playerCount <= 1) return 1;
        return Mathf.Clamp(Mathf.Max(2, playerCount / 2), 1, playerCount);
    }

    private IEnumerator RaceRoutine()
    {
        racePhase.Value = PhaseNone;
        raceTime.Value = 0f;

        // 1. on attend que chaque joueur ait sa voiture
        float wait = 0f;
        while (wait < 12f && !AllCarsSpawned()) { wait += Time.deltaTime; yield return null; }
        yield return new WaitForSeconds(0.5f);

        ResetRaceData();
        DrawCards();
        for (int i = 0; i < players.Count; i++)   // les bots piochent tout de suite
            if (players[i].isBot) { PlayerData p = players[i]; p.revealed = true; players[i] = p; }
        racePhase.Value = PhaseDraw;

        // 2. pioche : chacun retourne sa carte (ou auto après 20 s)
        float drawT = 0f;
        while (drawT < 20f && !AllRevealed()) { drawT += Time.deltaTime; yield return null; }
        for (int i = 0; i < players.Count; i++)
        {
            PlayerData p = players[i];
            if (!p.revealed) { p.revealed = true; players[i] = p; }
        }
        yield return new WaitForSeconds(1.5f);

        // 3. décompte
        racePhase.Value = PhaseCountdown;
        for (int c = 3; c > 0; c--)
        {
            raceCountdown.Value = c;
            yield return new WaitForSeconds(1f);
        }
        raceCountdown.Value = 0;

        // 4. course
        racePhase.Value = PhaseRacing;
        raceTime.Value = 0f;
        lastNextCp.Clear();
        for (int i = 0; i < players.Count; i++)
        {
            PlayerData p = players[i];
            p.cpDeadline = checkpointTimeout;
            players[i] = p;
        }
        float lastPointsSync = 0f;
        while (racePhase.Value == PhaseRacing)
        {
            float dt = Time.deltaTime;
            raceTime.Value += dt;
            UpdateRace(dt, ref lastPointsSync);
            yield return null;
        }
        raceRoutine = null;
    }

    private bool AllCarsSpawned()
    {
        if (players.Count == 0) return false;
        for (int i = 0; i < players.Count; i++)
            if (GetPlayer(players[i].id) == null) return false;
        return true;
    }

    private bool AllRevealed()
    {
        if (players.Count == 0) return true;
        for (int i = 0; i < players.Count; i++)
            if (!players[i].revealed) return false;
        return true;
    }

    private static Player GetPlayer(ulong id)
    {
        Player registered = Player.ById(id);
        if (registered != null) return registered;
        if (IsBotId(id)) return null;
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.ConnectedClients.TryGetValue(id, out var client) || client.PlayerObject == null) return null;
        return client.PlayerObject.GetComponent<Player>();
    }

    private void ResetRaceData()
    {
        leadTime.Clear();
        finishedCount = 0;
        firstFinishAt = -1f;
        for (int i = 0; i < players.Count; i++)
        {
            PlayerData p = players[i];
            p.targetNum = -1; p.revealed = false; p.points = 0; p.place = i + 1; p.finishPlace = 0; p.laps = 0;
            p.missed = false; p.dnf = false; p.cpDeadline = 0f;
            players[i] = p;
            leadTime[p.id] = 0f;
        }
    }

    /// <summary>
    /// Pioche : n joueurs, max(2, n/2) cartes différentes parmi 1..cardCount.
    /// Chaque carte différente est piochée au moins une fois, les autres joueurs en reçoivent une déjà sortie
    /// -> plusieurs joueurs doivent se battre pour la même place.
    /// </summary>
    private void DrawCards()
    {
        int n = players.Count;
        if (n == 0) return;
        int pool = Mathf.Max(1, Mathf.Min(cardCount, n));
        int distinct = Mathf.Min(DistinctCardsFor(n), pool);

        List<int> numbers = new();
        for (int i = 1; i <= pool; i++) numbers.Add(i);
        Shuffle(numbers);
        List<int> chosen = numbers.GetRange(0, distinct);

        List<int> deck = new(chosen);                       // 1 de chaque carte différente
        while (deck.Count < n) deck.Add(chosen[UnityEngine.Random.Range(0, chosen.Count)]);
        Shuffle(deck);

        for (int i = 0; i < n; i++)
        {
            PlayerData p = players[i];
            p.targetNum = deck[i];
            players[i] = p;
        }
    }

    private static void Shuffle(List<int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>Un joueur retourne sa carte (appelé par le client qui pioche).</summary>
    [Rpc(SendTo.Server)]
    public void RevealCardRpc(RpcParams rpcParams = default)
    {
        ulong sender = rpcParams.Receive.SenderClientId;
        for (int i = 0; i < players.Count; i++)
        {
            if (players[i].id != sender) continue;
            PlayerData p = players[i];
            if (!p.revealed) { p.revealed = true; players[i] = p; }
            return;
        }
    }

    private void UpdateRace(float dt, ref float lastPointsSync)
    {
        int n = players.Count;
        if (n == 0) return;

        // progression de chaque joueur
        var order = new List<(int index, float progress)>();
        for (int i = 0; i < n; i++)
        {
            PlayerData p = players[i];
            Player car = GetPlayer(p.id);
            float progress = car != null ? car.Progress : 0f;
            if (p.finishPlace > 0) progress = 1e9f - p.finishPlace;   // les arrivés restent devant, dans l'ordre d'arrivée
            else if (p.dnf) progress = -1e9f + progress * 1e-6f;      // les éliminés restent derrière
            order.Add((i, progress));
        }
        order.Sort((a, b) => b.progress.CompareTo(a.progress));

        bool pointsDue = Time.time - lastPointsSync > 0.25f;
        if (pointsDue) lastPointsSync = Time.time;

        for (int rank = 0; rank < order.Count; rank++)
        {
            int i = order[rank].index;
            PlayerData p = players[i];
            bool changed = false;

            int place = rank + 1;
            if (p.place != place) { p.place = place; changed = true; }

            Player car = GetPlayer(p.id);
            int laps = car != null ? car.LapsDone.Value : 0;
            if (p.laps != laps) { p.laps = laps; changed = true; }

            bool racing = p.finishPlace == 0 && !p.dnf;

            // checkpoint raté : pas de points tant qu'il n'est pas revenu le passer
            bool missed = racing && car != null && car.MissedCheckpoint.Value;
            if (p.missed != missed) { p.missed = missed; changed = true; }

            // anti-AFK : chaque nouveau checkpoint repousse la limite ; limite dépassée = éliminé
            if (racing && car != null)
            {
                ulong nextCp = car.NextCheckpointId.Value;
                if (!lastNextCp.TryGetValue(p.id, out ulong known) || known != nextCp)
                {
                    if (lastNextCp.ContainsKey(p.id)) { p.cpDeadline = raceTime.Value + checkpointTimeout; changed = true; }
                    lastNextCp[p.id] = nextCp;
                }
                if (checkpointTimeout > 0f && raceTime.Value > p.cpDeadline)
                {
                    p.dnf = true; p.missed = false; changed = true;
                    Debug.Log($"Player {p.id} eliminated (no checkpoint for {checkpointTimeout}s)");
                }
            }

            // points : temps passé en tête
            if (racing && !p.dnf)
            {
                if (place == 1 && !p.missed) leadTime[p.id] += dt;
                if (pointsDue)
                {
                    int pts = Mathf.RoundToInt(leadTime[p.id] * leadPointsPerSecond);
                    if (p.points != pts) { p.points = pts; changed = true; }
                }
            }

            // arrivée
            if (p.finishPlace == 0 && !p.dnf && laps >= totalLaps)
            {
                p.finishPlace = ++finishedCount;
                if (firstFinishAt < 0f) firstFinishAt = Time.time;
                changed = true;
            }

            if (changed) players[i] = p;
        }

        int dnfCount = 0;
        for (int i = 0; i < n; i++) if (players[i].dnf && players[i].finishPlace == 0) dnfCount++;
        bool everyoneDone = finishedCount + dnfCount >= n;
        bool graceOver = firstFinishAt >= 0f && Time.time - firstFinishAt > finishGraceSeconds;
        if (everyoneDone || graceOver) EndRace();
    }

    private void EndRace()
    {
        int n = players.Count;

        // les joueurs qui n'ont pas fini sont classés selon leur progression, les éliminés (AFK) en dernier
        var rest = new List<(int index, float progress)>();
        for (int i = 0; i < n; i++)
            if (players[i].finishPlace == 0)
            {
                Player car = GetPlayer(players[i].id);
                float prog = car != null ? car.Progress : 0f;
                if (players[i].dnf) prog -= 1e9f;
                rest.Add((i, prog));
            }
        rest.Sort((a, b) => b.progress.CompareTo(a.progress));
        foreach (var r in rest)
        {
            PlayerData p = players[r.index];
            p.finishPlace = ++finishedCount;
            players[r.index] = p;
        }

        // score final : (temps en tête + points d'arrivée) x multiplicateur si bonne place
        for (int i = 0; i < n; i++)
        {
            PlayerData p = players[i];
            float lead = leadTime.TryGetValue(p.id, out float t) ? t * leadPointsPerSecond : 0f;
            float basePts = Mathf.Max(0, n - p.finishPlace) * finishPointsPerPlace;
            float total = lead + basePts;
            if (p.finishPlace == p.targetNum) total *= Mathf.Max(1, rightPlaceMultiplier);
            if (p.dnf) total = 0f;   // éliminé pour AFK : aucun point
            p.points = Mathf.RoundToInt(total);
            p.place = p.finishPlace;
            players[i] = p;
        }

        racePhase.Value = PhaseFinished;
    }
}
