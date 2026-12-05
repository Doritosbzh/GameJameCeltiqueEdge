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

    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private Transform[] viewpoints;

    private int _currentViewpointIndex = 0;
    #endregion //Variables

    #region Functions
    #region Initialization
    public void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
    }

    public void Start()
    {
        FindCheckpoint();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        playerInput.enabled = IsOwner;
        if (IsOwner)
            CameraManager.Instance.SetViewPoint(viewpoints[_currentViewpointIndex]);
    }

    public override void OnGainedOwnership()
    {
        base.OnGainedOwnership();
        playerInput.enabled = true;
        CameraManager.Instance.SetViewPoint(viewpoints[0]);
    }

    public override void OnLostOwnership()
    {
        base.OnLostOwnership();
        playerInput.enabled = false;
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
        if (id != nextCheckpoint.Id)
            return; //wrong checkpoint broski

        if (nextCheckpoint.NextCheckpoint != null)
        {
            NextCheckpointId.Value = nextCheckpoint.NextCheckpoint.Id;
            nextCheckpoint = nextCheckpoint.NextCheckpoint;
            Debug.Log($"Player ('{name}':{PlayerId}) passed checkpoint ('{nextCheckpoint.name}':{nextCheckpoint.Id})");
        }
        else
        {
            Debug.Log($"Player ('{name}':{PlayerId}) passed the last checkpoint!");
        }
    }

    public void FindCheckpoint()
    {
        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>();

        foreach (Checkpoint checkpoint in checkpoints)
        {
            if (checkpoint.Id != 0)
                continue;

            nextCheckpoint = checkpoint;
            UnityEditor.EditorUtility.SetDirty(this); // so the assignment gets saved
            return;
        }
    }

    private void Update()
    {
        if (!IsOwner) // only your own player controls your camera
            return;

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
