using UnityEngine;

namespace MXBikesMobile
{
    /// <summary>
    /// Arcade-simulation motorcycle controller foundation.
    /// Create a Rigidbody root, assign front/rear wheel contact transforms,
    /// and configure suspension anchors and wheel radii in the Inspector.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MotorcyclePhysicsController : MonoBehaviour
    {
        [System.Serializable] public class WheelUnit
        {
            public Transform mount;
            [Min(0.05f)] public float radius = 0.34f;
            [Min(0.05f)] public float suspensionTravel = 0.22f;
            [Min(0f)] public float spring = 32000f;
            [Min(0f)] public float damper = 4200f;
            [Range(0f, 2f)] public float grip = 1f;
            [HideInInspector] public float compression;
            [HideInInspector] public Vector3 contactPoint;
            [HideInInspector] public Vector3 contactNormal;
            [HideInInspector] public bool grounded;
        }

        [Header("Wheel contact")]
        public WheelUnit front = new WheelUnit();
        public WheelUnit rear = new WheelUnit();
        public LayerMask groundMask = ~0;
        [Header("Powertrain")]
        public float maxDriveForce = 4800f;
        public float maxBrakeForce = 6200f;
        public float engineBrake = 260f;
        [Range(0.5f, 2f)] public float finalDrive = 1f;
        [Range(0f, 1f)] public float clutch = 1f;
        [Header("Handling")]
        public float steeringTorque = 110f;
        public float leanTorque = 180f;
        public float airControlTorque = 65f;
        public float maxLeanDegrees = 48f;
        public float downforce = 22f;
        [Header("Surface grip")]
        [Range(0.1f, 2f)] public float dirtLongitudinalGrip = 0.78f;
        [Range(0.1f, 2f)] public float dirtLateralGrip = 0.62f;
        [Range(0.1f, 2f)] public float asphaltLongitudinalGrip = 1.18f;
        [Range(0.1f, 2f)] public float asphaltLateralGrip = 1.05f;
        public float asphaltGripMultiplier = 1f;
        [Header("Visuals")]
        public Transform visualBike;
        public Transform visualRider;

        Rigidbody body;
        float throttle, frontBrake, rearBrake, steer, riderLean, riderPitch;
        float wheelieAssist;
        public float SpeedKmh => Vector3.Dot(body.velocity, transform.forward) * 3.6f;
        public bool IsGrounded => front.grounded || rear.grounded;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = Mathf.Max(body.mass, 90f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.centerOfMass = new Vector3(0f, -0.28f, 0.05f);
        }

        /// <summary>Call from input layer with normalized values in [-1,1] / [0,1].</summary>
        public void SetInput(float gas, float frontBrakeInput, float rearBrakeInput,
            float steering, float lean, float pitch, float clutchValue)
        {
            throttle = Mathf.Clamp01(gas);
            frontBrake = Mathf.Clamp01(frontBrakeInput);
            rearBrake = Mathf.Clamp01(rearBrakeInput);
            steer = Mathf.Clamp(steering, -1f, 1f);
            riderLean = Mathf.Clamp(lean, -1f, 1f);
            riderPitch = Mathf.Clamp(pitch, -1f, 1f);
            clutch = Mathf.Clamp01(clutchValue);
        }

        void FixedUpdate()
        {
            if (!front.mount || !rear.mount) return;
            UpdateWheel(front, true);
            UpdateWheel(rear, false);
            ApplyPowerAndBrakes(front, true);
            ApplyPowerAndBrakes(rear, false);
            ApplyHandling();
            ApplyWeightTransfer();
            if (IsGrounded) body.AddForce(-transform.up * downforce * body.velocity.sqrMagnitude * 0.012f);
        }

        void UpdateWheel(WheelUnit wheel, bool isFront)
        {
            Vector3 up = transform.up;
            float rayLength = wheel.radius + wheel.suspensionTravel;
            if (Physics.Raycast(wheel.mount.position, -up, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
            {
                wheel.grounded = true;
                wheel.contactPoint = hit.point;
                wheel.contactNormal = hit.normal;
                float compression = Mathf.Clamp01((rayLength - hit.distance) / wheel.suspensionTravel);
                float compressionVelocity = (compression - wheel.compression) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
                wheel.compression = compression;
                float force = Mathf.Max(0f, compression * wheel.spring + compressionVelocity * wheel.damper);
                body.AddForceAtPosition(hit.normal * force, hit.point, ForceMode.Force);
            }
            else { wheel.grounded = false; wheel.compression = Mathf.MoveTowards(wheel.compression, 0f, Time.fixedDeltaTime * 4f); }
        }

        void ApplyPowerAndBrakes(WheelUnit wheel, bool isFront)
        {
            if (!wheel.grounded) return;
            Vector3 pointVelocity = body.GetPointVelocity(wheel.contactPoint);
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, wheel.contactNormal).normalized;
            Vector3 right = Vector3.Cross(wheel.contactNormal, forward).normalized;
            float longGrip = dirtLongitudinalGrip, latGrip = dirtLateralGrip;
            // Surface physics material named "Asphalt" selects the tarmac curve.
            Collider[] hits = Physics.OverlapSphere(wheel.contactPoint + wheel.contactNormal * 0.03f, 0.06f, groundMask);
            foreach (var c in hits)
                if (c.sharedMaterial && c.sharedMaterial.name.ToLowerInvariant().Contains("asphalt"))
                { longGrip = asphaltLongitudinalGrip * asphaltGripMultiplier; latGrip = asphaltLateralGrip * asphaltGripMultiplier; break; }

            float drive = isFront ? 0f : throttle * maxDriveForce * clutch * finalDrive;
            float brake = (isFront ? frontBrake : rearBrake) * maxBrakeForce;
            float longitudinalSpeed = Vector3.Dot(pointVelocity, forward);
            float desiredLongForce = drive - Mathf.Sign(longitudinalSpeed) * brake - longitudinalSpeed * engineBrake;
            float lateralSpeed = Vector3.Dot(pointVelocity, right);
            float desiredLatForce = -lateralSpeed * body.mass * 2.8f;
            float normalLoad = Mathf.Max(0f, Vector3.Dot(Physics.gravity * -1f, wheel.contactNormal) * body.mass * 0.5f);
            float maxLong = Mathf.Max(800f, normalLoad * 1.2f * longGrip * wheel.grip);
            float maxLat = Mathf.Max(700f, normalLoad * 1.1f * latGrip * wheel.grip);
            desiredLongForce = Mathf.Clamp(desiredLongForce, -maxLong, maxLong);
            desiredLatForce = Mathf.Clamp(desiredLatForce, -maxLat, maxLat);
            body.AddForceAtPosition(forward * desiredLongForce + right * desiredLatForce, wheel.contactPoint);
        }

        void ApplyHandling()
        {
            float speedFactor = Mathf.Clamp01(body.velocity.magnitude / 5f);
            float targetLean = -steer * maxLeanDegrees * speedFactor + riderLean * 18f;
            float currentLean = Vector3.SignedAngle(transform.up, Vector3.up, transform.forward);
            float leanError = Mathf.DeltaAngle(currentLean, targetLean);
            body.AddTorque(transform.forward * (leanError * leanTorque - Vector3.Dot(body.angularVelocity, transform.forward) * 24f), ForceMode.Force);
            body.AddTorque(transform.up * steer * steeringTorque * speedFactor, ForceMode.Force);
            if (!IsGrounded)
            {
                body.AddTorque(transform.right * (riderPitch * airControlTorque) + transform.forward * (-riderLean * airControlTorque), ForceMode.Force);
            }
        }

        void ApplyWeightTransfer()
        {
            // Rider input shifts the combined centre of mass smoothly; throttle alone
            // never snaps the rider backwards.
            Vector3 target = new Vector3(riderLean * 0.12f, -0.28f + riderPitch * 0.16f, -riderPitch * 0.22f);
            body.centerOfMass = Vector3.Lerp(body.centerOfMass, target, Time.fixedDeltaTime * 4f);
            if (visualRider)
            {
                Quaternion pose = Quaternion.Euler(-riderPitch * 12f, 0f, -riderLean * 14f);
                visualRider.localRotation = Quaternion.Slerp(visualRider.localRotation, pose, Time.fixedDeltaTime * 8f);
            }
            if (visualBike)
            {
                float lean = -steer * maxLeanDegrees * Mathf.Clamp01(body.velocity.magnitude / 5f);
                visualBike.localRotation = Quaternion.Slerp(visualBike.localRotation, Quaternion.Euler(0f, 0f, lean), Time.fixedDeltaTime * 7f);
            }
        }
    }
}