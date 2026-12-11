using UnityEngine;

namespace Showroom.Transformations
{
    /// <summary>
    /// Demonstrates Lecture 01 (Transformations):
    /// 1) Multi-level hierarchy (Turntable -> CarRoot -> WheelHub -> Wheel) showing local vs world space.
    /// 2) Per-frame translation, rotation, and scaling driven by Time.deltaTime.
    /// 3) Quaternion-based smooth steering (Quaternion.Slerp) to avoid gimbal lock.
    /// </summary>
    public class TurntableController : MonoBehaviour
    {
        [Header("Turntable Rotation (Parent)")]
        public float rotationSpeed = 14f;
        public bool isRotating = true;

        [Header("Hierarchy References (Parent -> Child -> Grandchild)")]
        public Transform carRoot;
        public Transform[] frontWheelHubs;
        public Transform[] allWheels;

        [Header("Scripted Hover / Scale Accent Ring (Time.deltaTime)")]
        public Transform floatingRing;
        public float hoverAmplitude = 0.08f;
        public float hoverFrequency = 1.6f;
        public float pulseScaleAmount = 0.035f;

        private Vector3 _ringBaseLocalPos;
        private Vector3 _ringBaseScale;
        private float _elapsed;

        private void Start()
        {
            if (floatingRing != null)
            {
                _ringBaseLocalPos = floatingRing.localPosition;
                _ringBaseScale = floatingRing.localScale;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;

            // 1. Rotate parent turntable in world/local Y using Time.deltaTime
            if (isRotating)
            {
                transform.Rotate(Vector3.up, rotationSpeed * dt, Space.Self);
            }

            // 2. Steer front WheelHubs smoothly with Quaternion.Slerp (local Z-up space of Ferrari 458 FBX)
            if (frontWheelHubs != null)
            {
                float steerAngle = Mathf.Sin(_elapsed * 0.65f) * 18f;
                Quaternion targetSteer = Quaternion.Euler(0f, 0f, steerAngle);
                foreach (var hub in frontWheelHubs)
                {
                    if (hub != null)
                    {
                        hub.localRotation = Quaternion.Slerp(hub.localRotation, targetSteer, dt * 3.5f);
                    }
                }
            }

            // 3. Spin grandchild Wheel meshes in local X space (compound transform with parent & hub!)
            if (allWheels != null && isRotating)
            {
                float wheelSpin = rotationSpeed * 3.2f * dt;
                foreach (var w in allWheels)
                {
                    if (w != null)
                    {
                        w.Rotate(Vector3.right, wheelSpin, Space.Self);
                    }
                }
            }

            // 4. Move, rotate, and scale floating accent ring each frame using Time.deltaTime
            if (floatingRing != null)
            {
                float wave = Mathf.Sin(_elapsed * hoverFrequency);
                floatingRing.localPosition = _ringBaseLocalPos + new Vector3(0f, wave * hoverAmplitude, 0f);
                floatingRing.Rotate(Vector3.up, -rotationSpeed * 1.4f * dt, Space.Self);
                float s = 1f + wave * pulseScaleAmount;
                floatingRing.localScale = new Vector3(_ringBaseScale.x * s, _ringBaseScale.y, _ringBaseScale.z * s);
            }
        }

        public void ToggleRotation()
        {
            isRotating = !isRotating;
        }

        public void CycleSpeed()
        {
            if (!isRotating)
            {
                isRotating = true;
                rotationSpeed = 14f;
            }
            else if (rotationSpeed < 25f)
            {
                rotationSpeed = 36f;
            }
            else
            {
                isRotating = false;
            }
        }
    }
}
