using UnityEngine;

namespace MXBikesMobile
{
    /// <summary>Simple playable input bridge: keyboard in Editor, touch zones on phones.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class DemoInputBridge : MonoBehaviour
    {
        public MotorcyclePhysicsController bike;
        [Range(0.1f, 1f)] public float steeringSensitivity = 1f;
        int gasFinger = -1, brakeFinger = -1, steerFinger = -1;
        float gas, brake;
        Vector2 steerStart, steerNow;

        void Update()
        {
            float steer = 0f, pitch = 0f;
#if UNITY_EDITOR || UNITY_STANDALONE
            gas = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
            steer = Input.GetAxisRaw("Horizontal");
            pitch = (Input.GetKey(KeyCode.LeftShift) ? -1f : 0f) + (Input.GetKey(KeyCode.Space) ? 1f : 0f);
#endif
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (t.position.x > Screen.width * .62f && t.position.y > Screen.height * .48f) gasFinger = t.fingerId;
                    else if (t.position.x > Screen.width * .62f) brakeFinger = t.fingerId;
                    else { steerFinger = t.fingerId; steerStart = t.position; steerNow = t.position; }
                }
                if (t.fingerId == gasFinger) gas = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled ? 0f : 1f;
                if (t.fingerId == brakeFinger) brake = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled ? 0f : 1f;
                if (t.fingerId == steerFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { steerFinger = -1; steer = 0f; }
                    else { steerNow = t.position; steer = Mathf.Clamp((steerNow.x - steerStart.x) / (Screen.width * .22f), -1f, 1f) * steeringSensitivity; }
                }
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == gasFinger) gasFinger = -1;
                    if (t.fingerId == brakeFinger) brakeFinger = -1;
                }
            }
            if (bike) bike.SetInput(gas, 0f, brake, steer, steer, pitch, 1f);
        }

        void OnGUI()
        {
            if (Application.isMobilePlatform)
            {
                GUI.color = new Color(1f, 1f, 1f, .45f);
                GUI.Box(new Rect(18, Screen.height - 145, 130, 115), "STEER\nDrag left / right");
                GUI.Box(new Rect(Screen.width - 150, Screen.height - 145, 130, 115), "GAS\nHold upper right");
                GUI.Box(new Rect(Screen.width - 150, 18, 130, 90), "BRAKE\nHold lower right");
                GUI.color = Color.white;
            }
        }
    }

    public sealed class DemoCameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 3.1f, -6.8f);
        public float smooth = 5f;
        void LateUpdate()
        {
            if (!target) return;
            Vector3 wanted = target.TransformPoint(offset);
            transform.position = Vector3.Lerp(transform.position, wanted, Time.deltaTime * smooth);
            transform.LookAt(target.position + Vector3.up * .8f);
        }
    }
}