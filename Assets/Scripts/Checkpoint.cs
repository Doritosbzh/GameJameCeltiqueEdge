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
    private void Awake() { BuildWire(); }
    private void OnEnable() { registry[Id] = this; if (wire != null) wire.enabled = true; }
    private void OnDisable() { if (registry.TryGetValue(Id, out Checkpoint c) && c == this) registry.Remove(Id); if (wire != null) wire.enabled = false; }
    private void OnDestroy() { if (wire != null) Destroy(wire.gameObject); }
    #endregion //Initialization

    #region Visible in builds (the Gizmos below only exist in the editor)
    private static readonly Color NormalColor = new Color(0.2f, 1f, 0.45f, 0.9f);     // vert, comme le gizmo
    private static readonly Color NextColor = new Color(1f, 0.25f, 0.55f, 1f);        // violet-rouge : prochain checkpoint
    private static Checkpoint highlighted;

    private LineRenderer wire;
    private bool isNext;

    /// <summary>Met en évidence le prochain checkpoint du joueur local (les autres restent verts).</summary>
    public static void Highlight(Checkpoint next)
    {
        if (highlighted == next) return;
        if (highlighted != null) highlighted.SetNext(false);
        highlighted = next;
        if (next != null) next.SetNext(true);
    }

    private void SetNext(bool on)
    {
        isNext = on;
        if (wire != null) RuntimeLines.SetColor(wire, on ? NextColor : NormalColor);
    }

    /// <summary>Cube filaire autour du collider : l'équivalent runtime de Gizmos.DrawWireCube.</summary>
    private void BuildWire()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Vector3 c, s;
        if (col is BoxCollider box) { c = box.center; s = box.size; }
        else { c = transform.InverseTransformPoint(col.bounds.center); s = Vector3.one; }

        Vector3[] k = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            Vector3 local = c + new Vector3(((i & 1) == 0 ? -1 : 1) * s.x, ((i & 2) == 0 ? -1 : 1) * s.y, ((i & 4) == 0 ? -1 : 1) * s.z) * 0.5f;
            k[i] = transform.TransformPoint(local);
        }
        // un seul tracé qui passe sur les 12 arêtes du cube
        int[] order = { 0, 1, 3, 2, 0, 4, 5, 1, 5, 7, 3, 7, 6, 2, 6, 4 };
        Vector3[] path = new Vector3[order.Length];
        for (int i = 0; i < order.Length; i++) path[i] = k[order[i]];

        // racine de scène (pas enfant) : la largeur de ligne n'est pas déformée par l'échelle du checkpoint
        wire = RuntimeLines.Create(null, "CheckpointWire_" + name);
        wire.positionCount = path.Length;
        wire.SetPositions(path);
        RuntimeLines.SetColor(wire, NormalColor);
        wire.widthMultiplier = 0.4f;
    }

    private void LateUpdate()
    {
        if (wire == null) return;
        // la ligne s'épaissit avec la distance pour rester visible de loin
        Camera cam = Camera.main;
        float d = cam != null ? Vector3.Distance(cam.transform.position, transform.position) : 60f;
        float w = Mathf.Clamp(d * 0.006f, 0.3f, 3f);
        wire.widthMultiplier = isNext ? w * 2f : w;
    }
    #endregion //Visible in builds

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
