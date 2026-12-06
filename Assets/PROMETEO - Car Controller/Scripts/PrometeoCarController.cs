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

  void OnAccelerate(InputValue v) { if (!aiControlled) throttleInput = v.Get<float>(); }
  void OnBrake(InputValue v) { if (!aiControlled) reverseInput = v.Get<float>(); } // S / L2 : brake while moving forward, then reverse
  void OnSteer(InputValue v) { if (!aiControlled) steerInput = v.Get<float>(); }
  void OnHandbrake(InputValue v) { if (!aiControlled) handbrakeInput = v.Get<float>(); }

  [HideInInspector] public bool locked; // true = car is held in place (card draw, countdown...)
  [HideInInspector] public bool aiControlled; // true = driven by a BotDriver (keyboard / gamepad ignored)

  /// <summary>Input for bots. throttle/brake 0..1, steer -1..1.</summary>
  public void SetAIInput(float throttle, float brake, float steer, bool handbrake)
  {
    aiControlled = true;
    throttleInput = Mathf.Clamp01(throttle);
    reverseInput = Mathf.Clamp01(brake);
    steerInput = Mathf.Clamp(steer, -1f, 1f);
    handbrakeInput = handbrake ? 1f : 0f;
  }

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
  [Header("Brakes")]
  [Tooltip("Extra arcade deceleration (m/s²) at full brake, on top of the wheel brakes.")]
  [Range(0f, 60f)]
  public float brakeDeceleration = 22f;
  [Tooltip("Below this speed (km/h), holding brake starts reversing instead of braking.")]
  [Range(1f, 20f)]
  public float reverseEngageSpeed = 5f;

  [Header("Arcade handling")]
  [Tooltip("Turn rate (deg/s) at full lock at low / medium speed.")]
  [Range(30f, 250f)]
  public float turnRateLow = 115f;
  [Tooltip("Turn rate (deg/s) at full lock at high speed (Steer Reference Speed).")]
  [Range(10f, 150f)]
  public float turnRateHigh = 50f;
  [Tooltip("How strongly the car follows the wanted turn rate. Higher = more direct, no wobble / spin-out.")]
  [Range(0f, 20f)]
  public float yawResponse = 7f;

  [Header("Drift (handbrake + steer)")]
  [Tooltip("Minimum speed (km/h) to start a drift.")]
  [Range(10f, 120f)]
  public float driftMinSpeed = 35f;
  [Tooltip("Turn rate (deg/s) while drifting with the stick held into the turn.")]
  [Range(30f, 250f)]
  public float driftTurnRate = 95f;
  [Tooltip("How fast the slide realigns with the car while drifting. Lower = bigger drift angle.")]
  [Range(0.5f, 8f)]
  public float driftAlign = 3f;
  [Tooltip("Drift time (s) needed for boost level 1, 2 and 3.")]
  public float[] driftTierTimes = { 0.7f, 1.6f, 2.8f };
  [Tooltip("Boost duration (s) per drift level when the handbrake is released.")]
  [Range(0f, 2f)]
  public float boostDurationPerTier = 0.45f;
  [Tooltip("Boost push (m/s²).")]
  [Range(0f, 60f)]
  public float boostAcceleration = 18f;

  [Header("Steering feel")]
  [Tooltip("Gamepad stick response. 1 = linear, higher = more precise near the center. Full stick = full lock.")]
  [Range(1f, 3f)]
  public float stickCurve = 1.6f;
  [Tooltip("How fast the wheel recenters with the keyboard (per second).")]
  [Range(2f, 20f)]
  public float keyboardSteerReturn = 10f;
  [Tooltip("Speed (km/h) at which steering reduction is at its maximum.")]
  [Range(60f, 400f)]
  public float steerReferenceSpeed = 180f;
  [Tooltip("How much the front wheels follow a slide on their own (0 = off).")]
  [Range(0f, 1f)]
  public float counterSteerAssist = 0.35f;

  float driftAmount;          // 0 = full grip, 1 = full drift
  float rearBaseStiffnessL, rearBaseStiffnessR;
  float steerTarget;          // current smoothed steering input -1..1
  bool touchControlsSetup = false;

  bool driftActive;           // handbrake drift in progress
  float driftDir;             // -1 left, +1 right (locked when the drift starts)
  float driftTime;            // charge of the current drift (s)
  float boostTimer;           // remaining mini-turbo (s)

  /// <summary>Boost level reached by the current drift (0 to 3).</summary>
  public int DriftTier { get; private set; }
  public bool IsDriftActive => driftActive;
  public bool IsBoosting => boostTimer > 0f;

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

    // ---- Read input (keyboard/gamepad, bot or touch) ----
    float throttle = throttleInput, reverse = reverseInput, steer = steerInput, handbrake = handbrakeInput;
    if (useTouchControls && touchControlsSetup && !aiControlled)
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
      driftActive = false; driftTime = 0f; DriftTier = 0; boostTimer = 0f;
      return;
    }
    throttle = Mathf.Clamp01(throttle);
    reverse = Mathf.Clamp01(reverse);
    bool handbrakeHeld = handbrake > 0.1f;

    // ---- Car data ----
    Vector3 localVel = transform.InverseTransformDirection(carRigidbody.linearVelocity);
    localVelocityX = localVel.x;
    localVelocityZ = localVel.z;
    carSpeed = localVel.z * 3.6f; // signed km/h
    float speedKmh = Mathf.Abs(carSpeed);
    float speed01 = Mathf.Clamp01(speedKmh / Mathf.Max(1, maxSpeed));
    bool grounded = rearLeftCollider.isGrounded || rearRightCollider.isGrounded;
    float maxMotor = accelerationMultiplier * 60f;

    // ---- Drift state (handbrake + steer = drift, release = boost) ----
    UpdateDrift(dt, handbrakeHeld, Mathf.Clamp(steer, -1f, 1f), speedKmh, grounded);
    isTractionLocked = handbrakeHeld;
    isDrifting = driftActive || (grounded && speedKmh > 15f && Mathf.Abs(localVelocityX) > 2.5f);

    // ---- Steering input (smoothed) ----
    // Gamepad stick / bot: analog & progressive, full stick = full lock.
    // Keyboard: eased in, fast return to center.
    float rawSteer = Mathf.Clamp(steer, -1f, 1f);
    Gamepad pad = Gamepad.current;
    bool analogSteer = aiControlled || (pad != null && Mathf.Abs(pad.leftStick.x.ReadValue()) > 0.001f);
    float steerGoal, steerRate;
    if (aiControlled)
    {
      steerGoal = rawSteer;
      steerRate = 8f;
    }
    else if (analogSteer)
    {
      float t = Mathf.Clamp01(Mathf.InverseLerp(0f, 0.95f, Mathf.Abs(rawSteer))); // >=0.95 => full lock
      steerGoal = Mathf.Sign(rawSteer) * Mathf.Pow(t, stickCurve);
      steerRate = 14f;
    }
    else
    {
      steerGoal = rawSteer;
      bool buildingUp = Mathf.Abs(steerGoal) > Mathf.Abs(steerTarget) && steerGoal * steerTarget >= 0f;
      steerRate = buildingUp ? 5f + 4f * steeringSpeed : keyboardSteerReturn;
    }
    steerTarget = Mathf.MoveTowards(steerTarget, steerGoal, dt * steerRate);
    steeringAxis = steerTarget;

    float steerSpeed01 = Mathf.Clamp01(speedKmh / Mathf.Min(maxSpeed, steerReferenceSpeed));
    float angle;
    if (driftActive)
    {
      // front wheels counter-steer visually while the rear slides
      angle = Mathf.Clamp(-driftDir * 12f + steerTarget * 18f, -maxSteeringAngle, maxSteeringAngle);
    }
    else
    {
      angle = steerTarget * maxSteeringAngle * (1f - highSpeedSteerReduction * steerSpeed01);
      // Counter-steer assist: when the car slides, the front wheels help to follow the slide.
      if (localVelocityZ > 3f && grounded)
      {
        float slip = Mathf.Atan2(localVelocityX, localVelocityZ) * Mathf.Rad2Deg;
        angle += Mathf.Clamp(slip * counterSteerAssist, -15f, 15f);
      }
    }
    frontLeftCollider.steerAngle = angle;
    frontRightCollider.steerAngle = angle;

    // ---- Engine / brakes ----
    // Pressing reverse while going forward = BRAKE. It only reverses once (almost) stopped.
    float engageMs = reverseEngageSpeed / 3.6f;
    float braking = 0f, drive = 0f;
    if (reverse > 0.05f && localVelocityZ > engageMs) braking = reverse;          // forward + brake pedal
    else if (throttle > 0.05f && localVelocityZ < -engageMs) braking = throttle;  // backward + gas pedal
    else drive = throttle - reverse;

    float motor = 0f, brake = 0f;
    if (braking > 0f)
    {
      throttleAxis = Mathf.MoveTowards(throttleAxis, 0f, dt * 6f);
      brake = Mathf.Max(brakeForce, maxMotor * 1.5f) * braking; // always stronger than the engine
      if (grounded)
      {
        Vector3 v = carRigidbody.linearVelocity;
        Vector3 h = new Vector3(v.x, 0f, v.z);
        float hMag = h.magnitude;
        if (hMag > 0.1f)
        {
          h -= h / hMag * Mathf.Min(hMag, brakeDeceleration * braking * dt);
          carRigidbody.linearVelocity = new Vector3(h.x, v.y, h.z);
        }
      }
    }
    else if (Mathf.Abs(drive) > 0.05f)
    {
      float limit = drive > 0f ? maxSpeed : maxReverseSpeed;
      // Smooth power falloff near top speed instead of a hard cut.
      float falloff = Mathf.Clamp01((limit - speedKmh) / (limit * 0.25f));
      throttleAxis = Mathf.MoveTowards(throttleAxis, drive, dt * 4f);
      motor = maxMotor * throttleAxis * falloff;
    }
    else
    {
      throttleAxis = Mathf.MoveTowards(throttleAxis, 0f, dt * 6f);
      brake = driftActive ? 0f : decelerationMultiplier * 25f; // gentle engine braking (none while drifting)
    }

    ApplyTorque(motor, brake);
    if (handbrakeHeld && !driftActive)
    {
      // handbrake without steering: rear wheels brake
      rearLeftCollider.brakeTorque = Mathf.Max(brake, maxMotor * 0.8f);
      rearRightCollider.brakeTorque = Mathf.Max(brake, maxMotor * 0.8f);
    }

    // ---- Mini-turbo after a drift ----
    if (boostTimer > 0f)
    {
      boostTimer -= dt;
      if (grounded) carRigidbody.AddForce(transform.forward * boostAcceleration, ForceMode.Acceleration);
    }

    // ---- Grip / turning ----
    driftAmount = Mathf.MoveTowards(driftAmount, driftActive ? 1f : 0f, dt * (driftActive ? 4f : 2.5f));
    float rearStiff = Mathf.Lerp(1f, 0.45f, driftAmount);
    SetRearStiffness(rearBaseStiffnessL * rearStiff, rearBaseStiffnessR * rearStiff);

    if (grounded)
    {
      float align = Mathf.Lerp(lateralGrip, driftAlign, driftAmount);
      // Rotate the velocity toward the car's heading WITHOUT losing speed.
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
        Vector3 dir = Vector3.Slerp(horiz / mag, fwd, Mathf.Clamp01(align * dt));
        horiz = dir * mag;
        carRigidbody.linearVelocity = new Vector3(horiz.x, vy, horiz.z);
      }

      // Arcade yaw control: the car turns at a predictable rate that depends on speed.
      // This is what makes keyboard driving easy (no twitchy 45° lock at 200 km/h, no spin-outs).
      if (Mathf.Abs(localVelocityZ) > 1f)
      {
        float desiredDeg;
        if (driftActive)
        {
          // stick into the drift = tight, neutral = medium, counter-steer = wide
          float into = Mathf.Clamp(0.55f + 0.45f * steerTarget * driftDir, 0.25f, 1f);
          desiredDeg = driftDir * driftTurnRate * into;
        }
        else
        {
          float rate = Mathf.Lerp(turnRateLow, turnRateHigh, steerSpeed01);
          float lowSpeedFade = Mathf.Clamp01(speedKmh / 20f); // a car can't turn on the spot
          desiredDeg = steerTarget * rate * lowSpeedFade * Mathf.Sign(localVelocityZ);
        }
        Vector3 av = carRigidbody.angularVelocity;
        float current = Vector3.Dot(av, transform.up);
        float next = Mathf.Lerp(current, desiredDeg * Mathf.Deg2Rad, 1f - Mathf.Exp(-yawResponse * dt));
        carRigidbody.angularVelocity = av + transform.up * (next - current);
      }

      // Mild downforce for stability at speed.
      carRigidbody.AddForce(-transform.up * (Mathf.Min(carRigidbody.linearVelocity.sqrMagnitude * 0.008f, 12f)), ForceMode.Acceleration);
    }
  }

  void UpdateDrift(float dt, bool handbrakeHeld, float steer, float speedKmh, bool grounded)
  {
    if (!driftActive)
    {
      if (handbrakeHeld && grounded && localVelocityZ > 0f && speedKmh > driftMinSpeed && Mathf.Abs(steer) > 0.3f)
      {
        driftActive = true;
        driftDir = Mathf.Sign(steer);
        driftTime = 0f;
        DriftTier = 0;
      }
      return;
    }

    bool cancelled = localVelocityZ < 0f || speedKmh < driftMinSpeed * 0.5f; // spun / crashed: no reward
    if (!handbrakeHeld || cancelled)
    {
      driftActive = false;
      if (!cancelled && DriftTier > 0) boostTimer = DriftTier * boostDurationPerTier;
      driftTime = 0f;
      DriftTier = 0;
      return;
    }

    // charges faster when the stick is held into the drift
    if (grounded) driftTime += dt * (steer * driftDir > 0.3f ? 1.3f : 0.8f);
    int tier = 0;
    if (driftTierTimes != null)
      for (int i = 0; i < driftTierTimes.Length && i < 3; i++)
        if (driftTime >= driftTierTimes[i]) tier = i + 1;
    DriftTier = tier;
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
