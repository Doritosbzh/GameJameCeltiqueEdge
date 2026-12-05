using UnityEngine;

namespace EzerealLIGHT
{
    public class EzerealWheelFrictionController : MonoBehaviour
    {
        [Header("Ezereal References")]
        [SerializeField] EzerealCarController ezerealCarController;

        [Header("Drift")]
        [SerializeField] float driftStiffnessMultiplier = 0.4f; // lower = slides more
        float rearBaseStiffness;

        [SerializeField] float driftBlendSpeed = 4f; // higher = snappier
        float driftTarget = 0f;
        float driftAmount = 0f;

        WheelFrictionCurve fLWSidewaysFriction;
        WheelFrictionCurve fRWSidewaysFriction;
        WheelFrictionCurve rLWSidewaysFriction;
        WheelFrictionCurve rRWSidewaysFriction;

        WheelFrictionCurve fLWForwardFriction;
        WheelFrictionCurve fRWForwardFriction;
        WheelFrictionCurve rLWForwardFriction;
        WheelFrictionCurve rRWForwardFriction;

        float defaultSideSlip, defaultSideValue;

        void Start()
        {
            if (ezerealCarController != null)
            {
                SetForwardFriction();
                SetSidewaysFriction();

                defaultSideSlip = rLWSidewaysFriction.extremumSlip;
                defaultSideValue = rLWSidewaysFriction.extremumValue;

                rearBaseStiffness = rLWSidewaysFriction.stiffness;
            }
            else
            {
                Debug.LogWarning("ezerealWheelFrictionController is missing ezerealCarController. Ignore it or attach one if you want to have friction controls.");
            }

        }

        void SetForwardFriction()
        {
            fLWForwardFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.frontLeftWheelCollider.forwardFriction.extremumSlip,
                extremumValue = ezerealCarController.frontLeftWheelCollider.forwardFriction.extremumValue,
                asymptoteSlip = ezerealCarController.frontLeftWheelCollider.forwardFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.frontLeftWheelCollider.forwardFriction.asymptoteValue,
                stiffness = ezerealCarController.frontLeftWheelCollider.forwardFriction.stiffness
            };

            fRWForwardFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.frontRightWheelCollider.forwardFriction.extremumSlip,
                extremumValue = ezerealCarController.frontRightWheelCollider.forwardFriction.extremumValue,
                asymptoteSlip = ezerealCarController.frontRightWheelCollider.forwardFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.frontRightWheelCollider.forwardFriction.asymptoteValue,
                stiffness = ezerealCarController.frontRightWheelCollider.forwardFriction.stiffness
            };

            rLWForwardFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.rearLeftWheelCollider.forwardFriction.extremumSlip,
                extremumValue = ezerealCarController.rearLeftWheelCollider.forwardFriction.extremumValue,
                asymptoteSlip = ezerealCarController.rearLeftWheelCollider.forwardFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.rearLeftWheelCollider.forwardFriction.asymptoteValue,
                stiffness = ezerealCarController.rearLeftWheelCollider.forwardFriction.stiffness
            };

            rRWForwardFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.rearRightWheelCollider.forwardFriction.extremumSlip,
                extremumValue = ezerealCarController.rearRightWheelCollider.forwardFriction.extremumValue,
                asymptoteSlip = ezerealCarController.rearRightWheelCollider.forwardFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.rearRightWheelCollider.forwardFriction.asymptoteValue,
                stiffness = ezerealCarController.rearRightWheelCollider.forwardFriction.stiffness
            };
        }

        void SetSidewaysFriction()
        {
            fLWSidewaysFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.frontLeftWheelCollider.sidewaysFriction.extremumSlip,
                extremumValue = ezerealCarController.frontLeftWheelCollider.sidewaysFriction.extremumValue,
                asymptoteSlip = ezerealCarController.frontLeftWheelCollider.sidewaysFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.frontLeftWheelCollider.sidewaysFriction.asymptoteValue,
                stiffness = ezerealCarController.frontLeftWheelCollider.sidewaysFriction.stiffness
            };

            fRWSidewaysFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.frontRightWheelCollider.sidewaysFriction.extremumSlip,
                extremumValue = ezerealCarController.frontRightWheelCollider.sidewaysFriction.extremumValue,
                asymptoteSlip = ezerealCarController.frontRightWheelCollider.sidewaysFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.frontRightWheelCollider.sidewaysFriction.asymptoteValue,
                stiffness = ezerealCarController.frontRightWheelCollider.sidewaysFriction.stiffness
            };

            rLWSidewaysFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.rearLeftWheelCollider.sidewaysFriction.extremumSlip,
                extremumValue = ezerealCarController.rearLeftWheelCollider.sidewaysFriction.extremumValue,
                asymptoteSlip = ezerealCarController.rearLeftWheelCollider.sidewaysFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.rearLeftWheelCollider.sidewaysFriction.asymptoteValue,
                stiffness = ezerealCarController.rearLeftWheelCollider.sidewaysFriction.stiffness
            };

            rRWSidewaysFriction = new WheelFrictionCurve
            {
                extremumSlip = ezerealCarController.rearRightWheelCollider.sidewaysFriction.extremumSlip,
                extremumValue = ezerealCarController.rearRightWheelCollider.sidewaysFriction.extremumValue,
                asymptoteSlip = ezerealCarController.rearRightWheelCollider.sidewaysFriction.asymptoteSlip,
                asymptoteValue = ezerealCarController.rearRightWheelCollider.sidewaysFriction.asymptoteValue,
                stiffness = ezerealCarController.rearRightWheelCollider.sidewaysFriction.stiffness
            };
        }

        public void StartDrifting(float handbrakeValue) { driftTarget = handbrakeValue; }
        public void StopDrifting() { driftTarget = 0f; }

        void FixedUpdate()
        {
            if (ezerealCarController == null) return;
            if (Mathf.Approximately(driftAmount, driftTarget)) return;

            driftAmount = Mathf.MoveTowards(driftAmount, driftTarget, driftBlendSpeed * Time.fixedDeltaTime);

            float s = rearBaseStiffness * Mathf.Lerp(1f, driftStiffnessMultiplier, driftAmount);
            rLWSidewaysFriction.stiffness = s;
            rRWSidewaysFriction.stiffness = s;

            ezerealCarController.rearLeftWheelCollider.sidewaysFriction = rLWSidewaysFriction;
            ezerealCarController.rearRightWheelCollider.sidewaysFriction = rRWSidewaysFriction;
        }
    }
}
