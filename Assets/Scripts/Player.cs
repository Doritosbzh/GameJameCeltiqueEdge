using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class Player : NetworkBehaviour
{
    #region Variables
    /// <summary>Id dans GameManager.players : id du client, ou id de bot (voir GameManager.BotIdBase).</summary>
    public ulong PlayerId => IsBot.Value ? BotId.Value : OwnerClientId;

    /// <summary>Voiture pilotée par l'IA (possédée par l'hôte, jamais par un joueur).</summary>
    public NetworkVariable<bool> IsBot { get; private set; } = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkVariable<ulong> BotId { get; private set; } = new NetworkVariable<ulong>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    /// <summary>true quand la voiture a dépassé son prochain checkpoint sans passer dedans.</summary>
    public NetworkVariable<bool> MissedCheckpoint { get; private set; } = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    /// <summary>Toutes les voitures spawnées (joueurs et bots), par PlayerId.</summary>
    private static readonly Dictionary<ulong, Player> registry = new Dictionary<ulong, Player>();
    public static Player ById(ulong id) => registry.TryGetValue(id, out Player p) && p != null ? p : null;

    /// <summary>Voiture du joueur de CETTE machine (pas un bot).</summary>
    private bool IsLocalHuman => IsOwner && !IsBot.Value;

    public Checkpoint NextCheckpoint => nextCheckpoint;

    [Tooltip("Distance (m) au-delà du prochain checkpoint, dans le sens de la piste, à partir de laquelle il est considéré comme raté")]
    [SerializeField] private float missedCheckpointDistance = 10f;

    /// <summary>
    /// Id of the checkpoint to pass next
    /// </summary>
    public NetworkVariable<ulong> NextCheckpointId { get; private set; } = new NetworkVariable<ulong>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    [SerializeField] private Checkpoint nextCheckpoint;
    private Checkpoint firstCheckpoint;

    /// <summary>Tours terminés (un tour = dernier checkpoint franchi).</summary>
    public NetworkVariable<int> LapsDone { get; private set; } = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    /// <summary>Index (dans CarSelector.carPrefabs) de la voiture choisie dans le menu.</summary>
    public NetworkVariable<int> CarIndex { get; private set; } = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [Header("Voiture du menu")]
    [Tooltip("Mêmes prefabs, dans le même ordre, que CarSelector.carPrefabs (scène Menu)")]
    [SerializeField] private GameObject[] carModels;

    private PrometeoCarController car;
    private LineRenderer guideLine;   // la "red guideline" : voiture -> prochain checkpoint (visible dans le build)

    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private Transform[] viewpoints;

    private int _currentViewpointIndex = 0;
    #endregion //Variables

    #region Functions
    #region Initialization
    public void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        car = GetComponent<PrometeoCarController>();

        guideLine = RuntimeLines.Create(transform, "NextCheckpointGuide");
        guideLine.positionCount = 2;
        guideLine.widthMultiplier = 0.3f;
        RuntimeLines.SetColor(guideLine, Color.violetRed);
        guideLine.enabled = false;   // seulement pour le joueur local
    }

    /// <summary>Change le prochain checkpoint et met à jour la mise en évidence (joueur local seulement).</summary>
    private void SetNextCheckpoint(Checkpoint cp)
    {
        nextCheckpoint = cp;
        if (IsLocalHuman) Checkpoint.Highlight(cp);
    }

    /// <summary>Appelé par l'hôte AVANT Spawn() : transforme cette voiture en bot.</summary>
    public void ConfigureAsBot(ulong botId)
    {
        IsBot.Value = true;
        BotId.Value = botId;
        CarIndex.Value = carModels != null && carModels.Length > 0 ? Random.Range(0, carModels.Length) : 0;
        if (playerInput != null) playerInput.enabled = false;
        if (car != null) car.aiControlled = true;
        BotDriver driver = gameObject.AddComponent<BotDriver>();
        driver.skill = Random.Range(0.85f, 1f);
        driver.laneOffset = Random.Range(-3f, 3f);
    }

    public void Start()
    {
        FindCheckpoint();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        registry[PlayerId] = this;
        if (IsBot.Value && car != null) car.aiControlled = true;

        playerInput.enabled = IsLocalHuman;
        guideLine.enabled = IsLocalHuman;
        if (IsLocalHuman && nextCheckpoint != null) Checkpoint.Highlight(nextCheckpoint);
        if (IsLocalHuman)
        {
            CameraManager.Instance.SetViewPoint(viewpoints[_currentViewpointIndex]);
            CarIndex.Value = CarSelector.SelectedIndex;   // la voiture choisie dans le menu
        }

        CarIndex.OnValueChanged += OnCarIndexChanged;
        ApplyCarVisual(CarIndex.Value);
    }

    public override void OnNetworkDespawn()
    {
        CarIndex.OnValueChanged -= OnCarIndexChanged;
        if (registry.TryGetValue(PlayerId, out Player p) && p == this) registry.Remove(PlayerId);
        base.OnNetworkDespawn();
    }

    private void OnCarIndexChanged(int previous, int current) => ApplyCarVisual(current);

    /// <summary>Applique la carrosserie (mesh + matériaux) de la voiture choisie dans le menu.</summary>
    private void ApplyCarVisual(int index)
    {
        if (carModels == null || carModels.Length == 0) return;
        index = (index % carModels.Length + carModels.Length) % carModels.Length;
        GameObject source = carModels[index];
        if (source == null) return;

        MeshRenderer srcBody = FindBody(source.transform);
        MeshRenderer dstBody = FindBody(transform);
        if (srcBody == null || dstBody == null) return;

        MeshFilter srcFilter = srcBody.GetComponent<MeshFilter>();
        MeshFilter dstFilter = dstBody.GetComponent<MeshFilter>();
        if (srcFilter != null && dstFilter != null && srcFilter.sharedMesh != null)
            dstFilter.sharedMesh = srcFilter.sharedMesh;
        dstBody.sharedMaterials = srcBody.sharedMaterials;
    }

    private static MeshRenderer FindBody(Transform root)
    {
        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
            if (mr.gameObject.name == "Body") return mr;
        return null;
    }

    public override void OnGainedOwnership()
    {
        base.OnGainedOwnership();
        if (IsBot.Value) return;   // un bot ne prend jamais le clavier ni la caméra
        playerInput.enabled = true;
        guideLine.enabled = true;
        if (nextCheckpoint != null) Checkpoint.Highlight(nextCheckpoint);
        CameraManager.Instance.SetViewPoint(viewpoints[0]);
    }

    public override void OnLostOwnership()
    {
        base.OnLostOwnership();
        playerInput.enabled = false;
        guideLine.enabled = false;
    }
    #endregion //Initialization

    #region Core
    public void NextView()
    {
        _currentViewpointIndex = (_currentViewpointIndex == viewpoints.Length - 1) ? 0 : _currentViewpointIndex + 1;
        CameraManager.Instance.SetViewPoint(viewpoints[_currentViewpointIndex]);
    }

    public void OnCheckpointPassed(ulong id)
    {
        if (!IsSpawned || !IsOwner)
            return; //seul le propriétaire fait avancer ses checkpoints (les NetworkVariable sont en écriture Owner)

        if (nextCheckpoint == null)
        {
            FindCheckpoint();
            if (nextCheckpoint == null) return;
        }

        if (id != nextCheckpoint.Id)
            return; //wrong checkpoint broski

        if (nextCheckpoint.NextCheckpoint != null)
        {
            NextCheckpointId.Value = nextCheckpoint.NextCheckpoint.Id;
            SetNextCheckpoint(nextCheckpoint.NextCheckpoint);
            MissedCheckpoint.Value = false;
            Debug.Log($"Player ('{name}':{PlayerId}) passed checkpoint ('{nextCheckpoint.name}':{nextCheckpoint.Id})");
        }
        else
        {
            // dernier checkpoint : un tour de plus, et on repart sur le premier
            LapsDone.Value++;
            MissedCheckpoint.Value = false;
            Debug.Log($"Player ('{name}':{PlayerId}) finished lap {LapsDone.Value}");
            if (firstCheckpoint != null)
            {
                SetNextCheckpoint(firstCheckpoint);
                NextCheckpointId.Value = firstCheckpoint.Id;
            }
        }
    }

    /// <summary>
    /// Progression pour le classement (serveur) : tours, checkpoint à atteindre, puis distance restante.
    /// Plus grand = plus devant.
    /// </summary>
    public float Progress
    {
        get
        {
            ulong next = NextCheckpointId.Value;
            Checkpoint cp = Checkpoint.ById(next);
            float dist = cp != null ? Vector3.Distance(transform.position, cp.transform.position) : 0f;
            return LapsDone.Value * 1_000_000f + next * 10_000f - Mathf.Min(dist, 9_999f);
        }
    }

    public void FindCheckpoint()
    {
        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>();

        foreach (Checkpoint checkpoint in checkpoints)
        {
            if (checkpoint.Id != 0)
                continue;

            SetNextCheckpoint(checkpoint);
            firstCheckpoint = checkpoint;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this); // so the assignment gets saved
#endif
            return;
        }
    }

    private void LateUpdate()
    {
        // red guideline : de la voiture au prochain checkpoint
        if (guideLine != null && guideLine.enabled && nextCheckpoint != null)
        {
            guideLine.SetPosition(0, transform.position + Vector3.up * 0.8f);
            guideLine.SetPosition(1, nextCheckpoint.transform.position + Vector3.up * 1.2f);
        }
    }

    private void Update()
    {
        if (!IsOwner) // only your own player (and the host's bots) are driven here
            return;

        // La voiture reste bloquée pendant la pioche des cartes, le décompte, et si le joueur est éliminé (AFK)
        GameManager gm = GameManager.instance;
        int phase = gm != null && gm.IsSpawned ? gm.racePhase.Value : GameManager.PhaseNone;
        if (car != null)
        {
            bool dnf = gm != null && gm.IsSpawned && gm.TryGetData(PlayerId, out PlayerData me) && me.dnf;
            car.locked = phase == GameManager.PhaseDraw || phase == GameManager.PhaseCountdown || dnf;
        }

        UpdateMissedCheckpoint(phase);

        if (IsBot.Value)
            return;

        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            NextView();
    }
    /// <summary>
    /// Checkpoint raté : la voiture est passée à côté du prochain checkpoint et continue la piste.
    /// On regarde si elle est « devant » le checkpoint dans le sens de la piste (vers le checkpoint suivant).
    /// </summary>
    private void UpdateMissedCheckpoint(int phase)
    {
        bool missed = false;
        if (phase == GameManager.PhaseRacing && nextCheckpoint != null)
        {
            Vector3 cp = nextCheckpoint.transform.position;
            Checkpoint after = nextCheckpoint.NextCheckpoint != null ? nextCheckpoint.NextCheckpoint : firstCheckpoint;
            Checkpoint before = nextCheckpoint.Id > 0 ? Checkpoint.ById(nextCheckpoint.Id - 1)
                              : LapsDone.Value > 0 ? LastCheckpoint() : null;

            // « normale » de la porte : moyenne des directions arrivée (précédent -> prochain) et départ (prochain -> suivant)
            Vector3 dirIn = before != null && before != nextCheckpoint ? Flat(cp - before.transform.position).normalized : Vector3.zero;
            Vector3 dirOut = after != null && after != nextCheckpoint ? Flat(after.transform.position - cp).normalized : Vector3.zero;
            Vector3 n = dirIn + dirOut;
            if (n.sqrMagnitude < 0.1f) n = dirIn.sqrMagnitude > 0f ? dirIn : dirOut;   // épingle à 180° : on garde l'arrivée

            if (n.sqrMagnitude > 0.01f)
                missed = Vector3.Dot(Flat(transform.position - cp), n.normalized) > missedCheckpointDistance;
        }
        if (MissedCheckpoint.Value != missed) MissedCheckpoint.Value = missed;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private Checkpoint LastCheckpoint()
    {
        Checkpoint c = firstCheckpoint;
        int guard = 0;
        while (c != null && c.NextCheckpoint != null && guard++ < 1000) c = c.NextCheckpoint;
        return c;
    }
    #endregion //Core

    #region Dev
#if UNITY_EDITOR
    public void OnDrawGizmos()
    {
        if (nextCheckpoint)
        {
            Gizmos.color = Color.violetRed;
            Gizmos.DrawLine(transform.position, nextCheckpoint.transform.position);
        }
    }

    public void OnValidate()
    {
        if (nextCheckpoint != null || !gameObject.scene.IsValid())
            return;

        FindCheckpoint();
    }
#endif //UNITY_EDITOR
    #endregion //Dev
    #endregion //Functions
}
