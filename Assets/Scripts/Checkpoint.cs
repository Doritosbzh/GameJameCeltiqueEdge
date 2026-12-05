using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Checkpoint : MonoBehaviour
{
    private static readonly Dictionary<ulong, Checkpoint> registry = new Dictionary<ulong, Checkpoint>();

    /// <summary>Retrouve un checkpoint de la scène par son id (utilisé par le serveur pour classer les joueurs).</summary>
    public static Checkpoint ById(ulong id)
    {
        return registry.TryGetValue(id, out Checkpoint c) && c != null ? c : null;
    }

    #region Variables
    [field: SerializeField] public ulong Id { get; private set; }


    #region Links To Other Checkpoint
    [field: SerializeField] public Checkpoint NextCheckpoint { get; private set; }
    #endregion //Links To Other Checkpoint

    #region Components
    private Collider _collider;
    #endregion //Components

    #endregion //Variables

    #region Functions
    #region Initialization
    private void OnEnable() { registry[Id] = this; }
    private void OnDisable() { if (registry.TryGetValue(Id, out Checkpoint c) && c == this) registry.Remove(Id); }
    #endregion //Initialization

    #region Core
    public void OnTriggerEnter(Collider other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (!player)
            return;

        player.OnCheckpointPassed(Id);
        /*if (other.CompareTag("Player"))
        {
            var player = other.GetComponent<Player>();
            if (player)
            {
                player.CurrentCheckpoint = this;
            }
        }*/
    }

    #endregion //Core

    #region Dev
#if UNITY_EDITOR
    public void OnDrawGizmos()
    {
        if (NextCheckpoint)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(_collider.bounds.center, NextCheckpoint._collider.bounds.center);
        }
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(_collider.bounds.center, _collider.bounds.size);
    }

    public void OnValidate()
    {
        _collider = GetComponent<Collider>();
        _collider.isTrigger = true;

        if (NextCheckpoint)
        {
            NextCheckpoint.Id = Id + 1;
            NextCheckpoint.OnValidate();
        }
    }
#endif //UNITY_EDITOR
    #endregion //Dev
    #endregion //Functions
}
