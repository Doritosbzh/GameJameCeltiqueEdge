using UnityEngine;

// Chase camera. Can be placed on the camera OR on any other object (e.g. the car itself):
// if this object has no Camera component, Camera.main is moved instead.
public class CameraFollow : MonoBehaviour
{
	public Transform carTransform;
	[Tooltip("Optional. Leave empty to use the Camera on this object, or Camera.main.")]
	public Transform cameraTransform;
	[Range(1, 10)]
	public float followSpeed = 2;
	[Range(1, 10)]
	public float lookSpeed = 5;
	[Tooltip("Offset of the camera relative to the car (car local space). Used if 'Use Initial Offset' is off.")]
	public Vector3 offset = new Vector3(0f, 4f, -8f);
	[Tooltip("Keep the camera's starting position relative to the car as the offset.")]
	public bool useInitialOffset = false;

	Vector3 localOffset;
	float yaw;

	void Start()
	{
		if (carTransform == null) carTransform = transform;
		if (cameraTransform == null)
		{
			if (GetComponent<Camera>() != null) cameraTransform = transform;
			else if (Camera.main != null) cameraTransform = Camera.main.transform;
			else
			{
				// The scene camera is not tagged MainCamera, so fall back to any camera in the scene.
				Camera any = FindFirstObjectByType<Camera>();
				if (any != null) cameraTransform = any.transform;
			}
		}
		if (cameraTransform == null)
		{
			Debug.LogWarning("CameraFollow: no camera found.", this);
			enabled = false;
			return;
		}

		yaw = carTransform.eulerAngles.y;
		localOffset = useInitialOffset
			? Quaternion.Euler(0f, -yaw, 0f) * (cameraTransform.position - carTransform.position)
			: offset;
	}

	void LateUpdate()
	{
		// Follow the car's heading only (ignore pitch/roll so bumps don't shake the camera).
		float targetYaw = carTransform.eulerAngles.y;
		yaw = Mathf.LerpAngle(yaw, targetYaw, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));

		// The position is not smoothed: the car is already interpolated, and lerping the position
		// against a moving target causes visible stutter. Only the rotation is smoothed.
		cameraTransform.position = carTransform.position + Quaternion.Euler(0f, yaw, 0f) * localOffset;

		Vector3 lookDir = carTransform.position - cameraTransform.position;
		if (lookDir.sqrMagnitude > 0.0001f)
		{
			Quaternion rot = Quaternion.LookRotation(lookDir, Vector3.up);
			cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, rot, lookSpeed * Time.deltaTime);
		}
	}
}
