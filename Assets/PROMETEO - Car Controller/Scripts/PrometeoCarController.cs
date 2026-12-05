/*
MESSAGE FROM CREATOR: This script was coded by Mena. You can use it in your games either these are commercial or
personal projects. You can even add or remove functions as you wish. However, you cannot sell copies of this
script by itself, since it is originally distributed as a free product.
I wish you the best for your project. Good luck!

P.S: If you need more cars, you can check my other vehicle assets on the Unity Asset Store, perhaps you could find
something useful for your game. Best regards, Mena.
*/

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class PrometeoCarController : MonoBehaviour
{

  //CAR SETUP

  [Space(20)]
  //[Header("CAR SETUP")]
  [Space(10)]
  [Range(20, 400)]
  public int maxSpeed = 90; //The maximum speed that the car can reach in km/h.
  [Range(10, 120)]
  public int maxReverseSpeed = 45; //The maximum speed that the car can reach while going on reverse in km/h.
  [Range(1, 30)]
  public int accelerationMultiplier = 2; // How fast the car can accelerate. 1 is a slow acceleration and 10 is the fastest.
  [Space(10)]
  [Range(10, 45)]
  public int maxSteeringAngle = 27; // The maximum angle that the tires can reach while rotating the steering wheel.
  [Range(0.1f, 1f)]
  public float steeringSpeed = 0.5f; // How fast the steering wheel turns.
  [Space(10)]
  [Range(100, 600)]
  public int brakeForce = 350; // The strength of the wheel brakes.
  [Range(1, 10)]
  public int decelerationMultiplier = 2; // How fast the car decelerates when the user is not using the throttle.
  [Range(1, 10)]
  public int handbrakeDriftMultiplier = 5; // How much grip the car loses when the user hit the handbrake.
  [Space(10)]
  public Vector3 bodyMassCenter; // This is a vector that contains the center of mass of the car. I recommend to set this value
                                 // in the points x = 0 and z = 0 of your car. You can select the value that you want in the y axis,
                                 // however, you must notice that the higher this value is, the more unstable the car becomes.
                                 // Usually the y value goes from 0 to 1.5.

  //WHEELS

  //[Header("WHEELS")]

  /*
  The following variables are used to store the wheels' data of the car. We need both the mesh-only game objects and wheel
  collider components of the wheels. The wheel collider components and 3D meshes of the wheels cannot come from the same
  game object; they must be separate game objects.
  */
  public GameObject frontLeftMesh;
  public WheelCollider frontLeftCollider;
  [Space(10)]
  public GameObject frontRightMesh;
  public WheelCollider frontRightCollider;
  [Space(10)]
  public GameObject rearLeftMesh;
  public WheelCollider rearLeftCollider;
  [Space(10)]
  public GameObject rearRightMesh;
  public WheelCollider rearRightCollider;

  //PARTICLE SYSTEMS

  [Space(20)]
  //[Header("EFFECTS")]
  [Space(10)]
  //The following variable lets you to set up particle systems in your car
  public bool useEffects = false;

  // The following particle systems are used as tire smoke when the car drifts.
  public ParticleSystem RLWParticleSystem;
  public ParticleSystem RRWParticleSystem;

  [Space(10)]
  // The following trail renderers are used as tire skids when the car loses traction.
  public TrailRenderer RLWTireSkid;
  public TrailRenderer RRWTireSkid;

  //SPEED TEXT (UI)

  [Space(20)]
  //[Header("UI")]
  [Space(10)]
  //The following variable lets you to set up a UI text to display the speed of your car.
  public bool useUI = false;
  public Text carSpeedText; // Used to store the UI object that is going to show the speed of the car.

  //SOUNDS

  [Space(20)]
  //[Header("Sounds")]
  [Space(10)]
  //The following variable lets you to set up sounds for your car such as the car engine or tire screech sounds.
  public bool useSounds = false;
  public AudioSource carEngineSound; // This variable stores the sound of the car engine.
  public AudioSource tireScreechSound; // This variable stores the sound of the tire screech (when the car is drifting).
  float initialCarEngineSoundPitch; // Used to store the initial pitch of the car engine sound.

  //CONTROLS

  [Space(20)]
  //[Header("CONTROLS")]
  [Space(10)]
  //The following variables lets you to set up touch controls for mobile devices.
  public bool useTouchControls = false;
  public GameObject throttleButton;
  PrometeoTouchInput throttlePTI;
  public GameObject reverseButton;
  PrometeoTouchInput reversePTI;
  public GameObject turnRightButton;
  PrometeoTouchInput turnRightPTI;
  public GameObject turnLeftButton;
  PrometeoTouchInput turnLeftPTI;
  public GameObject handbrakeButton;
  PrometeoTouchInput handbrakePTI;

  //CAR DATA

  [HideInInspector]
  public float carSpeed; // Used to store the speed of the car.
  [HideInInspector]
  public bool isDrifting; // Used to know whether the car is drifting or not.
  [HideInInspector]
  public bool isTractionLocked; // Used to know whether the traction of the car is locked or not.

  //PRIVATE VARIABLES

  /*
  IMPORTANT: The following variables should not be modified manually since their values are automatically given via script.
  */
  Rigidbody carRigidbody; // Stores the car's rigidbody.
  float steeringAxis; // Used to know whether the steering wheel has reached the maximum value. It goes from -1 to 1.
  float throttleAxis; // Used to know whether the throttle has reached the maximum value. It goes from -1 to 1.
  float driftingAxis;
  float localVelocityZ;
  float localVelocityX;
  /*
  The following variables are used to store information about sideways friction of the wheels (such as
  extremumSlip,extremumValue, asymptoteSlip, asymptoteValue and stiffness). We change this values to
  make the car to start drifting.
  */
  WheelFrictionCurve FLwheelFriction;
  float FLWextremumSlip;
  WheelFrictionCurve FRwheelFriction;
  float FRWextremumSlip;
  WheelFrictionCurve RLwheelFriction;
  float RLWextremumSlip;
  WheelFrictionCurve RRwheelFriction;
  float RRWextremumSlip;

  // INPUT (filled by PlayerInput "Send Messages")
  float throttleInput, reverseInput, steerInput, handbrakeInput;

  void OnAccelerate(InputValue v) { throttleInput = v.Get<float>(); }
  void OnBrake(InputValue v) { reverseInput = v.Get<float>(); } // S / reverse in this controller
  void OnSteer(InputValue v) { steerInput = v.Get<float>(); }
  void OnHandbrake(InputValue v) { handbrakeInput = v.Get<float>(); }

  [HideInInspector] public bool locked; // true = car is held in place (card draw, countdown...)

  [Space(10)]
  [Tooltip("Sideways grip while driving normally. Higher = car follows its wheels more (less 'crab').")]
  [Range(0f, 15f)]
  public float lateralGrip = 6f;
  [Tooltip("Fraction of the grip that is kept while the handbrake drift is fully engaged. Lower = longer slides.")]
  [Range(0f, 1f)]
  public float driftGrip = 0.4f;
  [Tooltip("Steering is reduced by this fraction at top speed, for stable high-speed driving.")]
  [Range(0f, 0.9f)]
  public float highSpeedSteerReduction = 0.6f;
  [Tooltip("Extra yaw help while drifting so the car rotates nicely into the slide.")]
  [Range(0f, 5f)]
  public float driftYawAssist = 0.3f;
  [Tooltip("Maximum spin rate (rad/s) allowed while drifting. Prevents spin-outs / U-turns.")]
  [Range(0.5f, 4f)]
  public float maxDriftYawRate = 1.4f;

  float driftAmount;          // 0 = full grip, 1 = full drift
  float rearBaseStiffnessL, rearBaseStiffnessR;
  float steerTarget;          // current smoothed steering input -1..1
  bool touchControlsSetup = false;

  void Start()
  {
    carRigidbody = GetComponent<Rigidbody>();
    carRigidbody.centerOfMass = bodyMassCenter;
    carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
    carRigidbody.angularDamping = 1f;

    rearBaseStiffnessL = rearLeftCollider.sidewaysFriction.stiffness;
    rearBaseStiffnessR = rearRightCollider.sidewaysFriction.stiffness;

    if (carEngineSound != null) initialCarEngineSoundPitch = carEngineSound.pitch;

    if (useUI) InvokeRepeating(nameof(CarSpeedUI), 0f, 0.1f);
    else if (carSpeedText != null) carSpeedText.text = "0";

    if (useSounds) InvokeRepeating(nameof(CarSounds), 0f, 0.1f);
    else
    {
      if (carEngineSound != null) carEngineSound.Stop();
      if (tireScreechSound != null) tireScreechSound.Stop();
    }

    if (!useEffects) StopEffects();

    if (useTouchControls)
    {
      if (throttleButton != null && reverseButton != null && turnRightButton != null &&
          turnLeftButton != null && handbrakeButton != null)
      {
        throttlePTI = throttleButton.GetComponent<PrometeoTouchInput>();
        reversePTI = reverseButton.GetComponent<PrometeoTouchInput>();
        turnLeftPTI = turnLeftButton.GetComponent<PrometeoTouchInput>();
        turnRightPTI = turnRightButton.GetComponent<PrometeoTouchInput>();
        handbrakePTI = handbrakeButton.GetComponent<PrometeoTouchInput>();
        touchControlsSetup = true;
      }
      else
      {
        Debug.LogWarning("Touch controls are not completely set up. You must drag and drop your scene buttons in the PrometeoCarController component.");
      }
    }
  }

  void FixedUpdate()
  {
    float dt = Time.fixedDeltaTime;

    // ---- Read input (keyboard/gamepad or touch) ----
    float throttle = throttleInput, reverse = reverseInput, steer = steerInput, handbrake = handbrakeInput;
    if (useTouchControls && touchControlsSetup)
    {
      throttle = throttlePTI.buttonPressed ? 1f : 0f;
      reverse = reversePTI.buttonPressed ? 1f : 0f;
      steer = (turnRightPTI.buttonPressed ? 1f : 0f) - (turnLeftPTI.buttonPressed ? 1f : 0f);
      handbrake = handbrakePTI.buttonPressed ? 1f : 0f;
    }
    if (locked)
    {
      ApplyTorque(0f, brakeForce * 2f);
      frontLeftCollider.steerAngle = 0f;
      frontRightCollider.steerAngle = 0f;
      return;
    }
    bool handbrakeHeld = handbrake > 0.1f;
    float drive = Mathf.Clamp(throttle - reverse, -1f, 1f);

    // ---- Car data ----
    Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
    localVelocityX = localVel.x;
    localVelocityZ = localVel.z;
    carSpeed = localVel.z * 3.6f; // signed km/h
    float speedKmh = Mathf.Abs(carSpeed);
    float speed01 = Mathf.Clamp01(speedKmh / Mathf.Max(1, maxSpeed));
    bool grounded = rearLeftCollider.isGrounded || rearRightCollider.isGrounded;

    isTractionLocked = handbrakeHeld;
    isDrifting = grounded && speedKmh > 15f && Mathf.Abs(localVelocityX) > 2.5f;

    // ---- Steering (speed sensitive, smoothed) ----
    steerTarget = Mathf.MoveTowards(steerTarget, Mathf.Clamp(steer, -1f, 1f), dt * (3f + 10f * steeringSpeed));
    steeringAxis = steerTarget;
    float angle = steerTarget * maxSteeringAngle * (1f - highSpeedSteerReduction * speed01);
    frontLeftCollider.steerAngle = angle;
    frontRightCollider.steerAngle = angle;

    // ---- Engine / brakes ----
    float motor = 0f, brake = 0f;
    bool wantsAgainstMotion = (drive > 0.1f && localVelocityZ < -1f) || (drive < -0.1f && localVelocityZ > 1f);
    if (wantsAgainstMotion && !handbrakeHeld)
    {
      brake = brakeForce;
    }
    else if (Mathf.Abs(drive) > 0.1f)
    {
      float limit = drive > 0f ? maxSpeed : maxReverseSpeed;
      // Smooth power falloff near top speed instead of a hard cut.
      float falloff = Mathf.Clamp01((limit - speedKmh) / (limit * 0.25f));
      throttleAxis = Mathf.MoveTowards(throttleAxis, drive, dt * 4f);
      motor = accelerationMultiplier * 60f * throttleAxis * falloff;
    }
    else
    {
      throttleAxis = Mathf.MoveTowards(throttleAxis, 0f, dt * 6f);
      brake = handbrakeHeld ? 0f : decelerationMultiplier * 25f; // gentle engine braking (none while drifting)
    }

    ApplyTorque(motor, brake);

    // ---- Grip / drift ----
    driftAmount = Mathf.MoveTowards(driftAmount, handbrakeHeld && speedKmh > 10f ? 1f : 0f, dt * (handbrakeHeld ? 2.5f : 2f));
    float rearStiff = Mathf.Lerp(1f, 0.75f, driftAmount);
    SetRearStiffness(rearBaseStiffnessL * rearStiff, rearBaseStiffnessR * rearStiff);

    if (grounded)
    {
      float grip = lateralGrip * Mathf.Lerp(1f, driftGrip, driftAmount);
      // Rotate the velocity toward the car's heading WITHOUT losing speed
      // (killing the sideways speed made the drift feel like braking).
      Vector3 horiz = carRigidbody.linearVelocity;
      float vy = horiz.y;
      horiz.y = 0f;
      float mag = horiz.magnitude;
      if (mag > 0.5f)
      {
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        fwd.Normalize();
        if (Vector3.Dot(horiz, fwd) < 0f) fwd = -fwd;
        Vector3 dir = Vector3.Slerp(horiz / mag, fwd, Mathf.Clamp01(grip * dt));
        horiz = dir * mag;
        carRigidbody.linearVelocity = new Vector3(horiz.x, vy, horiz.z);
      }

      // Help the car rotate into the slide while drifting.
      if (driftAmount > 0.05f)
        carRigidbody.AddTorque(transform.up * steerTarget * driftYawAssist * driftAmount * speed01 * 8f, ForceMode.Acceleration);

      // Hard cap on spin rate: the car can slide but never spins into a U-turn.
      Vector3 av = carRigidbody.angularVelocity;
      av.y = Mathf.Clamp(av.y, -maxDriftYawRate, maxDriftYawRate);
      carRigidbody.angularVelocity = av;

      // Mild downforce for stability at speed.
      carRigidbody.AddForce(-transform.up * (Mathf.Min(carRigidbody.linearVelocity.sqrMagnitude * 0.008f, 12f)), ForceMode.Acceleration);
    }
  }

  void Update()
  {
    DriftCarPS();
  }

  void LateUpdate()
  {
    AnimateWheelMeshes();
  }

  void ApplyTorque(float motor, float brake)
  {
    frontLeftCollider.motorTorque = motor;
    frontRightCollider.motorTorque = motor;
    rearLeftCollider.motorTorque = motor;
    rearRightCollider.motorTorque = motor;
    frontLeftCollider.brakeTorque = brake;
    frontRightCollider.brakeTorque = brake;
    rearLeftCollider.brakeTorque = brake;
    rearRightCollider.brakeTorque = brake;
  }

  void SetRearStiffness(float left, float right)
  {
    WheelFrictionCurve l = rearLeftCollider.sidewaysFriction;
    l.stiffness = left;
    rearLeftCollider.sidewaysFriction = l;
    WheelFrictionCurve r = rearRightCollider.sidewaysFriction;
    r.stiffness = right;
    rearRightCollider.sidewaysFriction = r;
  }

  public void CarSpeedUI()
  {
    if (useUI && carSpeedText != null)
      carSpeedText.text = Mathf.RoundToInt(Mathf.Abs(carSpeed)).ToString();
  }

  public void CarSounds()
  {
    if (!useSounds) return;
    if (carEngineSound != null)
      carEngineSound.pitch = initialCarEngineSoundPitch + carRigidbody.linearVelocity.magnitude / 25f;
    if (tireScreechSound != null)
    {
      bool screech = isDrifting || (isTractionLocked && Mathf.Abs(carSpeed) > 12f);
      if (screech && !tireScreechSound.isPlaying) tireScreechSound.Play();
      else if (!screech && tireScreechSound.isPlaying) tireScreechSound.Stop();
    }
  }

  void AnimateWheelMeshes()
  {
    UpdateWheel(frontLeftCollider, frontLeftMesh);
    UpdateWheel(frontRightCollider, frontRightMesh);
    UpdateWheel(rearLeftCollider, rearLeftMesh);
    UpdateWheel(rearRightCollider, rearRightMesh);
  }

  static void UpdateWheel(WheelCollider col, GameObject mesh)
  {
    if (col == null || mesh == null) return;
    col.GetWorldPose(out Vector3 pos, out Quaternion rot);
    mesh.transform.SetPositionAndRotation(pos, rot);
  }

  void StopEffects()
  {
    if (RLWParticleSystem != null) RLWParticleSystem.Stop();
    if (RRWParticleSystem != null) RRWParticleSystem.Stop();
    if (RLWTireSkid != null) RLWTireSkid.emitting = false;
    if (RRWTireSkid != null) RRWTireSkid.emitting = false;
  }

  public void DriftCarPS()
  {
    if (!useEffects) { StopEffects(); return; }

    if (RLWParticleSystem != null && RRWParticleSystem != null)
    {
      if (isDrifting)
      {
        if (!RLWParticleSystem.isPlaying) RLWParticleSystem.Play();
        if (!RRWParticleSystem.isPlaying) RRWParticleSystem.Play();
      }
      else
      {
        RLWParticleSystem.Stop();
        RRWParticleSystem.Stop();
      }
    }

    bool skid = (isTractionLocked || Mathf.Abs(localVelocityX) > 5f) && Mathf.Abs(carSpeed) > 12f;
    if (RLWTireSkid != null) RLWTireSkid.emitting = skid;
    if (RRWTireSkid != null) RRWTireSkid.emitting = skid;
  }
}
