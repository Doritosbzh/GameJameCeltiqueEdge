using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class Player : NetworkBehaviour
{
    #region Variables
    public ulong PlayerId => OwnerClientId;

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
        if (IsOwner) Checkpoint.Highlight(cp);
    }

    public void Start()
    {
        FindCheckpoint();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        playerInput.enabled = IsOwner;
        guideLine.enabled = IsOwner;
        if (IsOwner && nextCheckpoint != null) Checkpoint.Highlight(nextCheckpoint);
        if (IsOwner)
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
            Debug.Log($"Player ('{name}':{PlayerId}) passed checkpoint ('{nextCheckpoint.name}':{nextCheckpoint.Id})");
        }
        else
        {
            // dernier checkpoint : un tour de plus, et on repart sur le premier
            LapsDone.Value++;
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
        if (!IsOwner) // only your own player controls your camera
            return;

        // La voiture reste bloquée pendant la pioche des cartes et le décompte
        if (car != null)
        {
            GameManager gm = GameManager.instance;
            int phase = gm != null && gm.IsSpawned ? gm.racePhase.Value : GameManager.PhaseNone;
            car.locked = phase == GameManager.PhaseDraw || phase == GameManager.PhaseCountdown;
        }

        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            NextView();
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
