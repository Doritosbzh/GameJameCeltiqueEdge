using UnityEngine;

public class DriftSmoke : MonoBehaviour
{
    [SerializeField] WheelCollider wheel;
    [SerializeField] ParticleSystem smoke;   // Rate over Time = 0, Simulation Space = World
    [SerializeField] Rigidbody vehicleRB;

    [Header("Thresholds")]
    [SerializeField] float startSlip = 0.5f;  // smoke begins above this
    [SerializeField] float stopSlip = 0.3f;   // smoke ends below this
    [SerializeField] float minSpeed = 5f;     // m/s
    [SerializeField] float startupDelay = 1f; // ignore the settling period
    [SerializeField] float maxEmission = 40f;
    [SerializeField] bool debugSlip = false;

    float smoothedSlip, emitAccumulator;
    bool smoking;

    void FixedUpdate()
    {
        if (Time.timeSinceLevelLoad < startupDelay) return;

        float speed = vehicleRB.linearVelocity.magnitude;

        if (!wheel.GetGroundHit(out WheelHit hit) || speed < minSpeed)
        {
            smoking = false;
            smoothedSlip = 0f;
            return;
        }

        float raw = Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip));
        smoothedSlip = Mathf.Lerp(smoothedSlip, raw, 10f * Time.fixedDeltaTime);

        if (debugSlip) Debug.Log($"{name} slip: {smoothedSlip:F2}");

        // Hysteresis: needs to pass startSlip to begin, drop under stopSlip to end
        if (!smoking && smoothedSlip > startSlip) smoking = true;
        else if (smoking && smoothedSlip < stopSlip) smoking = false;
        if (!smoking) return;

        float rate = Mathf.Clamp01((smoothedSlip - stopSlip) * 2f) * maxEmission;
        emitAccumulator += rate * Time.fixedDeltaTime;
        int count = Mathf.FloorToInt(emitAccumulator);
        emitAccumulator -= count;

        if (count > 0)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = hit.point - vehicleRB.transform.forward * 0.3f
            };
            smoke.Emit(p, count);
        }
    }
}