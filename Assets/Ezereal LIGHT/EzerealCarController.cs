using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

namespace EzerealLIGHT
{
    public class EzerealCarController : MonoBehaviour // This is the main system resposible for car control.
    {
        [Header("Ezereal References")]

        [SerializeField] EzerealSoundController ezerealSoundController;
        [SerializeField] EzerealWheelFrictionController ezerealWheelFrictionController;

        [Header("References")]

        public Rigidbody vehicleRB;
        public WheelCollider frontLeftWheelCollider;
        public WheelCollider frontRightWheelCollider;
        public WheelCollider rearLeftWheelCollider;
        public WheelCollider rearRightWheelCollider;
        WheelCollider[] wheels;

        [SerializeField] Transform frontLeftWheelMesh;
        [SerializeField] Transform frontRightWheelMesh;
        [SerializeField] Transform rearLeftWheelMesh;
        [SerializeField] Transform rearRightWheelMesh;

        [Header("Settings")]
        public bool isStarted = true;

        public float maxForwardSpeed = 100f; // 100f default
        public float maxReverseSpeed = 30f; // 30f default
        public float horsePower = 1000f; // 100f0 default
        public float brakePower = 2000f; // 2000f default
        public float handbrakeForce = 3000f; // 3000f default
        public float maxSteerAngle = 30f; // 30f default
        public float steeringSpeed = 5f; // 0.5f default
        public float stopThreshold = 1f; // 1f default. At what speed car will make a full stop
        public float decelerationSpeed = 0.5f; // 0.5f default
        public float maxSteeringWheelRotation = 360f; // 360 for real steering wheel. 120 would be more suitable for racing.

        [Header("Drive Type")]
        public DriveTypes driveType = DriveTypes.RWD;

        [Header("Gearbox")]
        public AutomaticGears currentGear = AutomaticGears.Drive;

        [Header("Debug Info")]
        public bool stationary = true;
        [SerializeField] float currentSpeed = 0f;
        [SerializeField] float currentAccelerationValue = 0f;
        [SerializeField] float currentBrakeValue = 0f;
        [SerializeField] float currentHandbrakeValue = 0f;
        [SerializeField] float currentSteerAngle = 0f;
        [SerializeField] float targetSteerAngle = 0f;
        [SerializeField] float FrontLeftWheelRPM = 0f;
        [SerializeField] float FrontRightWheelRPM = 0f;
        [SerializeField] float RearLeftWheelRPM = 0f;
        [SerializeField] float RearRightWheelRPM = 0f;

        [SerializeField] float speedFactor = 0f; // Leave at zero. Responsible for smooth acceleration and near-top-speed slowdown.

        private void Awake()
        {
            wheels = new WheelCollider[]
            {
            frontLeftWheelCollider,
            frontRightWheelCollider,
            rearLeftWheelCollider,
            rearRightWheelCollider,
            };

            if (ezerealSoundController == null)
            {
                Debug.LogWarning("EzerealSoundController reference is missing. Ignore or attach one if you want to have engine sounds.");
            }

            if (ezerealWheelFrictionController == null)
            {
                Debug.LogWarning("EzerealWheelFrictionController reference is missing. Ignore or attach one if you want to have friction controls.");
            }

            if (vehicleRB == null)
            {
                Debug.LogError("VehicleRB reference is missing for EzerealCarController!");
            }

            if (isStarted)
            {
                Debug.Log("Car is started.");

                if (ezerealSoundController != null)
                {
                    ezerealSoundController.TurnOnEngineSound();
                }
            }
        }

        void OnStartCar()
        {
            isStarted = !isStarted;

            if (isStarted)
            {
                Debug.Log("Car started.");

                if (ezerealSoundController != null)
                {
                    ezerealSoundController.TurnOnEngineSound();
                }

            }
            else if (!isStarted)
            {
                Debug.Log("Car turned off");

                if (ezerealSoundController != null)
                {
                    ezerealSoundController.TurnOffEngineSound();
                }

                frontLeftWheelCollider.motorTorque = 0;
                frontRightWheelCollider.motorTorque = 0;
                rearLeftWheelCollider.motorTorque = 0;
                rearRightWheelCollider.motorTorque = 0;
            }


        }

        void OnAccelerate(InputValue accelerationValue)
        {
            currentAccelerationValue = accelerationValue.Get<float>();
            //Debug.Log("Acceleration: " + currentAccelerationValue.ToString());
        }

        void Acceleration()
        {
            if (isStarted)
            {
                if (currentGear == AutomaticGears.Drive)
                {
                    // Calculate how close the car is to top speed
                    // as a number from zero to one
                    speedFactor = Mathf.InverseLerp(0, maxForwardSpeed, currentSpeed);

                    // Use that to calculate how much torque is available 
                    // (zero torque at top speed)
                    float currentMotorTorque = Mathf.Lerp(horsePower, 0, speedFactor);

                    if (currentAccelerationValue > 0f && currentSpeed < maxForwardSpeed)
                    {
                        if (driveType == DriveTypes.RWD)
                        {
                            rearLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            rearRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                        }
                        else if (driveType == DriveTypes.FWD)
                        {
                            frontLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            frontRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                        }
                        else if (driveType == DriveTypes.AWD)
                        {
                            frontLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            frontRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            rearLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            rearRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                        }
                    }
                    else
                    {
                        frontLeftWheelCollider.motorTorque = 0;
                        frontRightWheelCollider.motorTorque = 0;
                        rearLeftWheelCollider.motorTorque = 0;
                        rearRightWheelCollider.motorTorque = 0;
                    }
                }

                if (currentGear == AutomaticGears.Reverse)
                {
                    if (currentAccelerationValue > 0f && currentSpeed > -maxReverseSpeed)
                    {
                        currentAccelerationValue = 1; //Invert Acceleration value

                        if (driveType == DriveTypes.RWD)
                        {
                            rearLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            rearRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                        }
                        else if (driveType == DriveTypes.FWD)
                        {
                            frontLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            frontRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                        }
                        else if (driveType == DriveTypes.AWD)
                        {
                            frontLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            frontRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            rearLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            rearRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                        }

                    }
                    else
                    {
                        frontLeftWheelCollider.motorTorque = 0;
                        frontRightWheelCollider.motorTorque = 0;
                        rearLeftWheelCollider.motorTorque = 0;
                        rearRightWheelCollider.motorTorque = 0;
                    }
                }
            }
        }

        void OnBrake(InputValue brakeValue)
        {
            currentBrakeValue = brakeValue.Get<float>();
            //Debug.Log("Brake:" + currentBrakeValue.ToString());
        }

        void Braking()
        {
            if (currentBrakeValue > 0f)
            {
                frontLeftWheelCollider.brakeTorque = currentBrakeValue * brakePower;
                frontRightWheelCollider.brakeTorque = currentBrakeValue * brakePower;
            }
            else
            {
                frontLeftWheelCollider.brakeTorque = 0;
                frontRightWheelCollider.brakeTorque = 0;
            }
        }

        void OnHandbrake(InputValue handbrakeValue)
        {
            currentHandbrakeValue = handbrakeValue.Get<float>();

            if (isStarted)
            {
                if (currentHandbrakeValue > 0)
                {
                    if (ezerealWheelFrictionController != null)
                    {
                        ezerealWheelFrictionController.StartDrifting(currentHandbrakeValue);
                    }
                }
                else
                {
                    if (ezerealWheelFrictionController != null)
                    {
                        ezerealWheelFrictionController.StopDrifting();
                    }
                }
            }
        }

        void Handbraking()
        {
            if (currentHandbrakeValue > 0f)
            {
                rearLeftWheelCollider.motorTorque = 0;
                rearRightWheelCollider.motorTorque = 0;
                rearLeftWheelCollider.brakeTorque = currentHandbrakeValue * handbrakeForce;
                rearRightWheelCollider.brakeTorque = currentHandbrakeValue * handbrakeForce;


            }
            else
            {
                rearLeftWheelCollider.brakeTorque = 0;
                rearRightWheelCollider.brakeTorque = 0;
            }
        }

        void OnSteer(InputValue turnValue)
        {
            targetSteerAngle = turnValue.Get<float>() * maxSteerAngle;
        }

        void Steering()
        {
            float adjustedspeedFactor = Mathf.InverseLerp(20, maxForwardSpeed, currentSpeed); //minimum speed affecting steerAngle is 20
            float adjustedTurnAngle = targetSteerAngle * (1 - adjustedspeedFactor); //based on current speed.
            currentSteerAngle = Mathf.Lerp(currentSteerAngle, adjustedTurnAngle, Time.deltaTime * steeringSpeed);

            frontLeftWheelCollider.steerAngle = currentSteerAngle;
            frontRightWheelCollider.steerAngle = currentSteerAngle;

            UpdateWheel(frontLeftWheelCollider, frontLeftWheelMesh);
            UpdateWheel(frontRightWheelCollider, frontRightWheelMesh);
            UpdateWheel(rearLeftWheelCollider, rearLeftWheelMesh);
            UpdateWheel(rearRightWheelCollider, rearRightWheelMesh);
        }

        void Slowdown()
        {
            if (vehicleRB != null)
            {
                if (currentAccelerationValue == 0 && currentBrakeValue == 0 && currentHandbrakeValue == 0)
                {
#if UNITY_6000_0_OR_NEWER
                    vehicleRB.linearVelocity = Vector3.Lerp(vehicleRB.linearVelocity, Vector3.zero, Time.deltaTime * decelerationSpeed);
#else
                    vehicleRB.velocity = Vector3.Lerp(vehicleRB.velocity, Vector3.zero, Time.deltaTime * decelerationSpeed);
#endif
                }
            }
        }

        void OnDownShift()
        {
            switch (currentGear)
            {
                case AutomaticGears.Reverse:
                    //Debug.Log("Reverse, can't go any lower");
                    break;

                case AutomaticGears.Neutral:
                    currentGear--;
                    break;

                case AutomaticGears.Drive:
                    currentGear--;
                    break;
            }
        }

        void OnUpShift()
        {
            switch (currentGear)
            {
                case AutomaticGears.Reverse:
                    currentGear++;

                    break;
                case AutomaticGears.Neutral:
                    currentGear++;
                    break;
                case AutomaticGears.Drive:
                    //Debug.Log("Drive, can't go any higher");
                    break;
            }
        }



        private void FixedUpdate()
        {
            Acceleration();

            Braking();

            Handbraking();

            Steering();

            Slowdown();

            if
                (
                    Mathf.Abs(frontLeftWheelCollider.rpm) < stopThreshold &&
                    Mathf.Abs(frontRightWheelCollider.rpm) < stopThreshold &&
                    Mathf.Abs(rearLeftWheelCollider.rpm) < stopThreshold &&
                    Mathf.Abs(rearRightWheelCollider.rpm) < stopThreshold
                )
            {
                stationary = true;
            }
            else
            {
                stationary = false;
            }

            if (vehicleRB != null) // Unity uses m/s as for default. So I convert from m/s to km/h. For mph use 2.23694f instead of 3.6f.
            {
#if UNITY_6000_0_OR_NEWER
                currentSpeed = Vector3.Dot(vehicleRB.gameObject.transform.forward, vehicleRB.linearVelocity);
                currentSpeed *= 3.6f;
#else
                currentSpeed = Vector3.Dot(vehicleRB.gameObject.transform.forward, vehicleRB.velocity);
                currentSpeed *= 3.6f; 
                UpdateSpeedText(currentSpeed);
#endif

            }


            FrontLeftWheelRPM = frontLeftWheelCollider.rpm;
            FrontRightWheelRPM = frontRightWheelCollider.rpm;
            RearLeftWheelRPM = rearLeftWheelCollider.rpm;
            RearRightWheelRPM = rearRightWheelCollider.rpm;
        }

        private void UpdateWheel(WheelCollider col, Transform mesh)
        {
            col.GetWorldPose(out Vector3 position, out Quaternion rotation);
            mesh.SetPositionAndRotation(position, rotation);
        }

        public bool InAir()
        {
            foreach (WheelCollider wheel in wheels)
            {
                if (wheel.GetGroundHit(out _))
                {
                    return false;
                }
            }
            return true;
        }
    }
}

/*

using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

namespace EzerealLIGHT
{
    public class EzerealCarController : MonoBehaviour // This is the main system resposible for car control.
    {
        [Header("Ezereal References")]

        [SerializeField] EzerealSoundController ezerealSoundController;
        [SerializeField] EzerealWheelFrictionController ezerealWheelFrictionController;

        [Header("References")]

        public Rigidbody vehicleRB;
        public WheelCollider frontLeftWheelCollider;
        public WheelCollider frontRightWheelCollider;
        public WheelCollider rearLeftWheelCollider;
        public WheelCollider rearRightWheelCollider;
        WheelCollider[] wheels;

        [SerializeField] Transform frontLeftWheelMesh;
        [SerializeField] Transform frontRightWheelMesh;
        [SerializeField] Transform rearLeftWheelMesh;
        [SerializeField] Transform rearRightWheelMesh;

        [Header("Settings")]
        public bool isStarted = true;

        public float maxForwardSpeed = 100f; // 100f default
        public float maxReverseSpeed = 30f; // 30f default
        public float horsePower = 1000f; // 100f0 default
        public float brakePower = 2000f; // 2000f default
        public float handbrakeForce = 3000f; // 3000f default
        public float maxSteerAngle = 30f; // 30f default
        public float steeringSpeed = 5f; // 0.5f default
        public float stopThreshold = 1f; // 1f default. At what speed car will make a full stop
        public float decelerationSpeed = 0.5f; // 0.5f default
        public float maxSteeringWheelRotation = 360f; // 360 for real steering wheel. 120 would be more suitable for racing.

        [Header("Drive Type")]
        public DriveTypes driveType = DriveTypes.RWD;

        [Header("Gearbox")]
        public AutomaticGears currentGear = AutomaticGears.Drive;

        [Header("Debug Info")]
        public bool stationary = true;
        [SerializeField] float currentSpeed = 0f;
        [SerializeField] float currentAccelerationValue = 0f;
        [SerializeField] float currentBrakeValue = 0f;
        [SerializeField] float currentHandbrakeValue = 0f;
        [SerializeField] float currentSteerAngle = 0f;
        [SerializeField] float targetSteerAngle = 0f;
        [SerializeField] float FrontLeftWheelRPM = 0f;
        [SerializeField] float FrontRightWheelRPM = 0f;
        [SerializeField] float RearLeftWheelRPM = 0f;
        [SerializeField] float RearRightWheelRPM = 0f;

        [SerializeField] float speedFactor = 0f; // Leave at zero. Responsible for smooth acceleration and near-top-speed slowdown.

        private void Awake()
        {
            wheels = new WheelCollider[]
            {
            frontLeftWheelCollider,
            frontRightWheelCollider,
            rearLeftWheelCollider,
            rearRightWheelCollider,
            };

            if (ezerealSoundController == null)
            {
                Debug.LogWarning("EzerealSoundController reference is missing. Ignore or attach one if you want to have engine sounds.");
            }

            if (ezerealWheelFrictionController == null)
            {
                Debug.LogWarning("EzerealWheelFrictionController reference is missing. Ignore or attach one if you want to have friction controls.");
            }

            if (vehicleRB == null)
            {
                Debug.LogError("VehicleRB reference is missing for EzerealCarController!");
            }

            if (isStarted)
            {
                Debug.Log("Car is started.");

                if (ezerealSoundController != null)
                {
                    ezerealSoundController.TurnOnEngineSound();
                }
            }
        }

        void OnStartCar()
        {
            isStarted = !isStarted;

            if (isStarted)
            {
                Debug.Log("Car started.");

                if (ezerealSoundController != null)
                {
                    ezerealSoundController.TurnOnEngineSound();
                }

            }
            else if (!isStarted)
            {
                Debug.Log("Car turned off");

                if (ezerealSoundController != null)
                {
                    ezerealSoundController.TurnOffEngineSound();
                }

                frontLeftWheelCollider.motorTorque = 0;
                frontRightWheelCollider.motorTorque = 0;
                rearLeftWheelCollider.motorTorque = 0;
                rearRightWheelCollider.motorTorque = 0;
            }


        }

        void OnAccelerate(InputValue accelerationValue)
        {
            currentAccelerationValue = accelerationValue.Get<float>();
            //Debug.Log("Acceleration: " + currentAccelerationValue.ToString());
        }

        void Acceleration()
        {
            if (isStarted)
            {
                if (currentGear == AutomaticGears.Drive)
                {
                    // Calculate how close the car is to top speed
                    // as a number from zero to one
                    speedFactor = Mathf.InverseLerp(0, maxForwardSpeed, currentSpeed);

                    // Use that to calculate how much torque is available 
                    // (zero torque at top speed)
                    float currentMotorTorque = Mathf.Lerp(horsePower, 0, speedFactor);

                    if (currentAccelerationValue > 0f && currentSpeed < maxForwardSpeed)
                    {
                        if (driveType == DriveTypes.RWD)
                        {
                            rearLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            rearRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                        }
                        else if (driveType == DriveTypes.FWD)
                        {
                            frontLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            frontRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                        }
                        else if (driveType == DriveTypes.AWD)
                        {
                            frontLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            frontRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            rearLeftWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                            rearRightWheelCollider.motorTorque = currentMotorTorque * currentAccelerationValue;
                        }
                    }
                    else
                    {
                        frontLeftWheelCollider.motorTorque = 0;
                        frontRightWheelCollider.motorTorque = 0;
                        rearLeftWheelCollider.motorTorque = 0;
                        rearRightWheelCollider.motorTorque = 0;
                    }
                }

                if (currentGear == AutomaticGears.Reverse)
                {
                    if (currentAccelerationValue > 0f && currentSpeed > -maxReverseSpeed)
                    {
                        currentAccelerationValue = 1; //Invert Acceleration value

                        if (driveType == DriveTypes.RWD)
                        {
                            rearLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            rearRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                        }
                        else if (driveType == DriveTypes.FWD)
                        {
                            frontLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            frontRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                        }
                        else if (driveType == DriveTypes.AWD)
                        {
                            frontLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            frontRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            rearLeftWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                            rearRightWheelCollider.motorTorque = -currentAccelerationValue * horsePower;
                        }

                    }
                    else
                    {
                        frontLeftWheelCollider.motorTorque = 0;
                        frontRightWheelCollider.motorTorque = 0;
                        rearLeftWheelCollider.motorTorque = 0;
                        rearRightWheelCollider.motorTorque = 0;
                    }
                }
            }
        }

        void OnBrake(InputValue brakeValue)
        {
            currentBrakeValue = brakeValue.Get<float>();
            //Debug.Log("Brake:" + currentBrakeValue.ToString());
        }

        void Braking()
        {
            if (currentBrakeValue > 0f)
            {
                frontLeftWheelCollider.brakeTorque = currentBrakeValue * brakePower;
                frontRightWheelCollider.brakeTorque = currentBrakeValue * brakePower;
            }
            else
            {
                frontLeftWheelCollider.brakeTorque = 0;
                frontRightWheelCollider.brakeTorque = 0;
            }
        }

        void OnHandbrake(InputValue handbrakeValue)
        {
            currentHandbrakeValue = handbrakeValue.Get<float>();

            if (isStarted)
            {
                if (currentHandbrakeValue > 0)
                {
                    if (ezerealWheelFrictionController != null)
                    {
                        ezerealWheelFrictionController.StartDrifting(currentHandbrakeValue);
                    }
                }
                else
                {
                    if (ezerealWheelFrictionController != null)
                    {
                        ezerealWheelFrictionController.StopDrifting();
                    }
                }
            }
        }

        void Handbraking()
        {
            if (currentHandbrakeValue > 0f)
            {
                rearLeftWheelCollider.motorTorque = 0;
                rearRightWheelCollider.motorTorque = 0;
                rearLeftWheelCollider.brakeTorque = currentHandbrakeValue * handbrakeForce;
                rearRightWheelCollider.brakeTorque = currentHandbrakeValue * handbrakeForce;


            }
            else
            {
                rearLeftWheelCollider.brakeTorque = 0;
                rearRightWheelCollider.brakeTorque = 0;
            }
        }

        void OnSteer(InputValue turnValue)
        {
            targetSteerAngle = turnValue.Get<float>() * maxSteerAngle;
        }

        void Steering()
        {
            float adjustedspeedFactor = Mathf.InverseLerp(20, maxForwardSpeed, currentSpeed); //minimum speed affecting steerAngle is 20
            float adjustedTurnAngle = targetSteerAngle * (1 - adjustedspeedFactor); //based on current speed.
            currentSteerAngle = Mathf.Lerp(currentSteerAngle, adjustedTurnAngle, Time.deltaTime * steeringSpeed);

            frontLeftWheelCollider.steerAngle = currentSteerAngle;
            frontRightWheelCollider.steerAngle = currentSteerAngle;

            UpdateWheel(frontLeftWheelCollider, frontLeftWheelMesh);
            UpdateWheel(frontRightWheelCollider, frontRightWheelMesh);
            UpdateWheel(rearLeftWheelCollider, rearLeftWheelMesh);
            UpdateWheel(rearRightWheelCollider, rearRightWheelMesh);
        }

        void Slowdown()
        {
            if (vehicleRB != null &&
                currentAccelerationValue == 0 && currentBrakeValue == 0 && currentHandbrakeValue == 0)
            {
                Vector3 v = vehicleRB.linearVelocity;
                Vector3 horizontal = new Vector3(v.x, 0f, v.z);
                horizontal = Vector3.Lerp(horizontal, Vector3.zero, Time.deltaTime * decelerationSpeed);
                v = new Vector3(horizontal.x, v.y, horizontal.z);

                vehicleRB.linearVelocity = v;
            }
        }
        void OnDownShift()
        {
            switch (currentGear)
            {
                case AutomaticGears.Reverse:
                    //Debug.Log("Reverse, can't go any lower");
                    break;

                case AutomaticGears.Neutral:
                    currentGear--;
                    break;

                case AutomaticGears.Drive:
                    currentGear--;
                    break;
            }
        }

        void OnUpShift()
        {
            switch (currentGear)
            {
                case AutomaticGears.Reverse:
                    currentGear++;

                    break;
                case AutomaticGears.Neutral:
                    currentGear++;
                    break;
                case AutomaticGears.Drive:
                    //Debug.Log("Drive, can't go any higher");
                    break;
            }
        }



        private void FixedUpdate()
        {
            Acceleration();

            Braking();

            Handbraking();

            Steering();

            Slowdown();

            if (!InAir() && currentHandbrakeValue == 0f)
            {
                Vector3 localVel = transform.InverseTransformDirection(vehicleRB.linearVelocity);
                localVel.x *= 0.95f;
                vehicleRB.linearVelocity = transform.TransformDirection(localVel);
            }

            if
                (
                    Mathf.Abs(frontLeftWheelCollider.rpm) < stopThreshold &&
                    Mathf.Abs(frontRightWheelCollider.rpm) < stopThreshold &&
                    Mathf.Abs(rearLeftWheelCollider.rpm) < stopThreshold &&
                    Mathf.Abs(rearRightWheelCollider.rpm) < stopThreshold
                )
            {
                stationary = true;
            }
            else
            {
                stationary = false;
            }

            if (vehicleRB != null) // Unity uses m/s as for default. So I convert from m/s to km/h. For mph use 2.23694f instead of 3.6f.
            {
                currentSpeed = Vector3.Dot(vehicleRB.gameObject.transform.forward, vehicleRB.linearVelocity);
                currentSpeed *= 3.6f;
            }

            FrontLeftWheelRPM = frontLeftWheelCollider.rpm;
            FrontRightWheelRPM = frontRightWheelCollider.rpm;
            RearLeftWheelRPM = rearLeftWheelCollider.rpm;
            RearRightWheelRPM = rearRightWheelCollider.rpm;
        }

        private void UpdateWheel(WheelCollider col, Transform mesh)
        {
            col.GetWorldPose(out Vector3 position, out Quaternion rotation);
            mesh.SetPositionAndRotation(position, rotation);
        }

        public bool InAir()
        {
            foreach (WheelCollider wheel in wheels)
            {
                if (wheel.GetGroundHit(out _))
                {
                    return false;
                }
            }
            return true;
        }
    }
}


*/