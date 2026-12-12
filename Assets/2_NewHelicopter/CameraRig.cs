using UnityEngine;

namespace NewHelicopter
{
    public class CameraRig : MonoBehaviour
    {
        public enum ViewMode
        {
            FirstPerson,
            Chase,
            Side,
            Orbit
        }

        public KeyCode cycleKey = KeyCode.C;
        public ViewMode mode = ViewMode.Chase;

        public float followSharpness = 6f;
        public float turnSharpness = 8f;
        public float focusHeight = 1.2f;

        public float firstPersonHeight = 1.6f;
        public float firstPersonForward = 2.4f;
        public float firstPersonPitch = 2f;

        public float chaseDistance = 13f;
        public float chasePitch = 17f;

        public float sideDistance = 13f;
        public float sidePitch = 6f;
        public bool sideOnRight = true;

        public float orbitDistance = 18f;
        public float orbitPitch = 22f;

        public float minDistance = 4f;
        public float maxDistance = 45f;
        public float minPitch = -25f;
        public float maxPitch = 80f;
        public float zoomStep = 2.5f;
        public float mouseSensitivity = 4f;

        private Transform target;
        private float distance;
        private float pitch;
        private float yawOffset;
        private float orbitYaw;

        private void Awake()
        {
            FollowTargetCamera follow = GetComponentInParent<FollowTargetCamera>();
            if (follow != null)
            {
                target = follow.Target;
                follow.enabled = false;
            }

            if (target == null)
            {
                HelicopterController player = FindObjectOfType<HelicopterController>();
                if (player != null)
                    target = player.transform;
            }

            ApplyDefaults();
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            ReadInput();

            Vector3 position;
            Quaternion rotation;
            GetPose(out position, out rotation);

            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            float turn = 1f - Mathf.Exp(-turnSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, position, blend);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, turn);
        }

        private void ReadInput()
        {
            if (Input.GetKeyDown(cycleKey))
            {
                SetMode((ViewMode)(((int)mode + 1) % 4));
                return;
            }

            if (mode == ViewMode.FirstPerson)
                return;

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
                distance = Mathf.Clamp(distance - scroll * zoomStep, minDistance, maxDistance);

            if (Input.GetMouseButton(1))
            {
                float x = Input.GetAxis("Mouse X") * mouseSensitivity;
                float y = Input.GetAxis("Mouse Y") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - y, minPitch, maxPitch);
                if (mode == ViewMode.Orbit)
                    orbitYaw += x;
                else
                    yawOffset += x;
            }
        }

        public void SetMode(ViewMode newMode)
        {
            mode = newMode;
            ApplyDefaults();
        }

        private void GetPose(out Vector3 position, out Quaternion rotation)
        {
            if (mode == ViewMode.FirstPerson)
            {
                position = target.position +
                           target.rotation * new Vector3(0f, firstPersonHeight, firstPersonForward);
                rotation = target.rotation * Quaternion.Euler(firstPersonPitch, 0f, 0f);
                return;
            }

            float yaw;
            if (mode == ViewMode.Orbit)
                yaw = orbitYaw;
            else
                yaw = target.eulerAngles.y + yawOffset;

            Vector3 focus = target.position + Vector3.up * focusHeight;
            position = focus + Quaternion.Euler(pitch, yaw, 0f) * (Vector3.back * distance);
            rotation = Quaternion.LookRotation(focus - position);
        }

        private void ApplyDefaults()
        {
            switch (mode)
            {
                case ViewMode.Chase:
                    distance = chaseDistance;
                    pitch = chasePitch;
                    yawOffset = 0f;
                    break;
                case ViewMode.Side:
                    distance = sideDistance;
                    pitch = sidePitch;
                    yawOffset = sideOnRight ? 90f : -90f;
                    break;
                case ViewMode.Orbit:
                    distance = orbitDistance;
                    pitch = orbitPitch;
                    orbitYaw = (target != null ? target.eulerAngles.y : 0f) + 35f;
                    break;
            }
        }
    }
}
