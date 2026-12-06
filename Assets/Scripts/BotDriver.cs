using UnityEngine;

/// <summary>
/// IA d'une voiture bot : suit les checkpoints, ralentit avant les virages,
/// se dégage quand elle est bloquée et se replace au dernier checkpoint si elle est perdue / retournée.
/// Ajoutée par le GameManager (hôte) sur les voitures bots ; ne tourne que chez le propriétaire (l'hôte).
/// </summary>
[RequireComponent(typeof(PrometeoCarController))]
public class BotDriver : MonoBehaviour
{
    [Tooltip("Facteur de vitesse max (0.8 = lent, 1 = rapide)")]
    public float skill = 0.92f;
    [Tooltip("Décalage latéral (m) par rapport au centre du checkpoint, pour que les bots ne se suivent pas en file")]
    public float laneOffset;
    [Tooltip("Vitesse max en ligne droite (km/h) avant le facteur skill")]
    public float straightSpeed = 230f;
    [Tooltip("Vitesse visée dans un virage à 90° (km/h)")]
    public float cornerSpeed = 75f;

    private PrometeoCarController car;
    private Player player;
    private Rigidbody rb;

    private float stuckTimer, reverseTimer, flippedTimer, lostTimer;
    private int stuckCount;
    private float reverseSteer;
    private Vector3 startPos;
    private Quaternion startRot;
    private bool hasStart;
    private ulong lastNextId = ulong.MaxValue;

    private void Awake()
    {
        car = GetComponent<PrometeoCarController>();
        player = GetComponent<Player>();
        rb = GetComponent<Rigidbody>();
        car.aiControlled = true;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private void FixedUpdate()
    {
        if (player == null || !player.IsSpawned || !player.IsOwner) return;

        if (car.locked)
        {
            car.SetAIInput(0f, 0f, 0f, false);
            stuckTimer = reverseTimer = flippedTimer = lostTimer = 0f;
            if (!hasStart) { startPos = rb.position; startRot = rb.rotation; hasStart = true; }
            return;
        }
        if (!hasStart) { startPos = rb.position; startRot = rb.rotation; hasStart = true; }

        Checkpoint next = player.NextCheckpoint;
        if (next == null) { car.SetAIInput(0f, 0f, 0f, false); return; }
        if (next.Id != lastNextId) { lastNextId = next.Id; stuckCount = 0; lostTimer = 0f; }

        Checkpoint after = next.NextCheckpoint != null ? next.NextCheckpoint : Checkpoint.ById(0);
        float dt = Time.fixedDeltaTime;
        Vector3 pos = rb.position;
        Vector3 a = next.transform.position;
        Vector3 b = after != null ? after.transform.position : a;

        // --- cible : le prochain checkpoint, un peu décalé, en anticipant le suivant quand on est proche ---
        Vector3 trackDir = Flat(b - a);
        if (trackDir.sqrMagnitude < 1f) trackDir = Flat(transform.forward);
        trackDir.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, trackDir);
        Vector3 target = a + side * laneOffset;
        float distToNext = Flat(a - pos).magnitude;
        if (!player.MissedCheckpoint.Value)
        {
            float blend = Mathf.InverseLerp(35f, 8f, distToNext);
            target = Vector3.Lerp(target, b + side * laneOffset, blend * 0.5f);
        }

        Vector3 to = Flat(target - pos);
        float angle = Vector3.SignedAngle(Flat(transform.forward), to, Vector3.up);
        float steer = Mathf.Clamp(angle / 30f, -1f, 1f);
        float speed = Vector3.Dot(rb.linearVelocity, transform.forward) * 3.6f;

        // --- vitesse visée : moins vite si le virage qui arrive est serré, ou si on est mal orienté ---
        float corner = Vector3.Angle(Flat(a - pos), trackDir);      // 0 = tout droit, 90 = virage sec
        float cornerNear = Mathf.InverseLerp(70f, 15f, distToNext);
        float vMax = Mathf.Min(car.maxSpeed, straightSpeed) * skill;
        float targetSpeed = Mathf.Lerp(vMax, cornerSpeed * skill, Mathf.Clamp01(corner / 90f) * cornerNear);
        targetSpeed = Mathf.Lerp(targetSpeed, 40f, Mathf.Clamp01((Mathf.Abs(angle) - 20f) / 70f));

        float throttle = 1f, brake = 0f;
        if (speed > targetSpeed + 8f) { throttle = 0f; brake = Mathf.Clamp01((speed - targetSpeed) / 40f); }
        else if (speed > targetSpeed) throttle = 0.3f;

        // --- bloqué contre un mur : marche arrière en braquant à l'opposé ---
        if (reverseTimer > 0f)
        {
            reverseTimer -= dt;
            car.SetAIInput(0f, 1f, reverseSteer, false);
            return;
        }
        if (Mathf.Abs(speed) < 6f) stuckTimer += dt; else stuckTimer = Mathf.Max(0f, stuckTimer - dt);
        if (stuckTimer > 1.5f)
        {
            stuckTimer = 0f;
            stuckCount++;
            reverseTimer = 1.3f;
            reverseSteer = -Mathf.Sign(angle);
            if (stuckCount >= 3) { Respawn(next); return; }
            car.SetAIInput(0f, 1f, reverseSteer, false);
            return;
        }

        // --- retourné, ou perdu (n'atteint pas le checkpoint) : on se replace ---
        if (transform.up.y < 0.4f) flippedTimer += dt; else flippedTimer = 0f;
        lostTimer += dt;
        if (flippedTimer > 2f || lostTimer > 20f) { Respawn(next); return; }

        car.SetAIInput(throttle, brake, steer, false);
    }

    /// <summary>Replace le bot sur le checkpoint précédent, tourné vers le prochain.</summary>
    private void Respawn(Checkpoint next)
    {
        Vector3 p; Quaternion r;
        Checkpoint prev = next.Id > 0 ? Checkpoint.ById(next.Id - 1) : null;
        if (prev == null && next.Id == 0 && player.LapsDone.Value > 0) prev = LastCheckpoint();

        if (prev != null)
        {
            p = prev.transform.position + Vector3.up * 1f;
            Vector3 dir = Flat(next.transform.position - prev.transform.position);
            r = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : rb.rotation;
        }
        else if (hasStart) { p = startPos + Vector3.up * 0.5f; r = startRot; }
        else return;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(p, r);
        rb.position = p;
        rb.rotation = r;
        stuckTimer = reverseTimer = flippedTimer = lostTimer = 0f;
        stuckCount = 0;
        car.SetAIInput(0f, 0f, 0f, false);
    }

    private static Checkpoint LastCheckpoint()
    {
        Checkpoint c = Checkpoint.ById(0);
        int guard = 0;
        while (c != null && c.NextCheckpoint != null && guard++ < 1000) c = c.NextCheckpoint;
        return c;
    }
}
