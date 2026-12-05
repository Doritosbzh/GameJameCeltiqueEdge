using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class Voiture : NetworkBehaviour
{
    public float vitesse = 10f;
    public float rotation = 100f;
    Rigidbody rb;

    void Awake() => rb = GetComponent<Rigidbody>();

    void FixedUpdate()
    {
        if (!IsSpawned || !IsOwner) return; // je ne conduis que ma voiture

        var k = Keyboard.current;
        if (k == null) return;

        float avance = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
        float tourne = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);

        Vector3 v = transform.forward * avance * vitesse;
        v.y = rb.linearVelocity.y; // garde la gravité
        rb.linearVelocity = v;

        float angle = tourne * avance * rotation * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0, angle, 0));
    }
}