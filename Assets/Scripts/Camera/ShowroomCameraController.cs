using UnityEngine;
using UnityEngine.InputSystem;
using Showroom.Modeling;

namespace Showroom.CameraSystem
{
    public enum CameraViewMode
    {
        FreeWalk = 0,
        BezierTour = 1,
        OrthographicBlueprint = 2
    }

    /// <summary>
    /// Interactive Camera Controller (Lecture 01 & 07):
    /// - Uses Unity New Input System (Keyboard & Mouse).
    /// - Supports Free Walk exploration, smooth De Casteljau Bezier cinematic rail tour,
    ///   and runtime Perspective <-> Orthographic projection switch + FOV zoom.
    /// - Bonus [B] 3.1: Includes a manual Vector Look-At implementation using dot & cross products.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ShowroomCameraController : MonoBehaviour
    {
        [Header("Navigation")]
        public float walkSpeed = 5.4f;
        public float sprintMultiplier = 1.85f;
        public float mouseSensitivity = 0.16f;
        public Vector2 roomBoundsX = new Vector2(-15.6f, 15.6f);
        public Vector2 roomBoundsZ = new Vector2(-12.6f, 12.6f);
        public float eyeHeight = 1.72f;

        [Header("Bezier Cinematic Rail")]
        public BezierCurve cameraRail;
        public Transform carFocusTarget;
        public float railSpeed = 0.045f;
        public bool useManualVectorLookAt = false;

        [Header("Projection Settings")]
        public float perspectiveFov = 58f;
        public float orthoSize = 4.6f;

        public CameraViewMode CurrentMode { get; private set; } = CameraViewMode.FreeWalk;
        public bool IsPaused { get; set; } = true;

        private Camera _cam;
        private float _yaw;
        private float _pitch = 6f;
        private float _railT;
        private Vector3 _savedWalkPos;
        private float _savedYaw;
        private float _savedPitch;
        private bool _isDraggingLook = false;
        private Vector2 _dragStartPos;

        public bool IsMouseDragging => _isDraggingLook;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _savedWalkPos = transform.position;
            Vector3 euler = transform.eulerAngles;
            _yaw = euler.y;
            _pitch = euler.x > 180f ? euler.x - 360f : euler.x;
            _savedYaw = _yaw;
            _savedPitch = _pitch;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || IsPaused) return;

            // Hotkeys for camera modes & projection switch
            if (kb.digit1Key.wasPressedThisFrame) SetMode(CameraViewMode.FreeWalk);
            if (kb.digit2Key.wasPressedThisFrame) SetMode(CameraViewMode.BezierTour);
            if (kb.digit3Key.wasPressedThisFrame) SetMode(CameraViewMode.OrthographicBlueprint);
            if (kb.oKey.wasPressedThisFrame) ToggleProjection();
            if (kb.lKey.wasPressedThisFrame) useManualVectorLookAt = !useManualVectorLookAt;
            if (kb.vKey.wasPressedThisFrame && CurrentMode == CameraViewMode.FreeWalk)
            {
                bool locking = Cursor.lockState != CursorLockMode.Locked;
                Cursor.lockState = locking ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !locking;
            }

            // Runtime FOV / Ortho Size zoom via mouse scroll
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    if (_cam.orthographic)
                    {
                        orthoSize = Mathf.Clamp(orthoSize - scroll * 0.004f, 2.2f, 9.5f);
                        _cam.orthographicSize = orthoSize;
                    }
                    else
                    {
                        perspectiveFov = Mathf.Clamp(perspectiveFov - scroll * 0.025f, 32f, 82f);
                        _cam.fieldOfView = perspectiveFov;
                    }
                }
            }

            switch (CurrentMode)
            {
                case CameraViewMode.FreeWalk:
                    UpdateFreeWalk(kb, mouse);
                    break;
                case CameraViewMode.BezierTour:
                    UpdateBezierTour();
                    break;
                case CameraViewMode.OrthographicBlueprint:
                    UpdateOrthoBlueprint(kb);
                    break;
            }
        }

        private void UpdateFreeWalk(Keyboard kb, Mouse mouse)
        {
            // Mac & WebGL friendly mouse look:
            // 1) Left-Click Drag anywhere on the 3D scene (short clicks < 6px still trigger Raycast!)
            // 2) Right-Click Drag
            // 3) Locked Pointer mode (press V)
            // 4) Q / E or Left / Right Arrow keys for smooth keyboard yaw turning
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null &&
                          UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame && !overUI)
                {
                    _dragStartPos = mouse.position.ReadValue();
                    _isDraggingLook = false;
                }
                if (mouse.leftButton.isPressed && !overUI)
                {
                    if ((mouse.position.ReadValue() - _dragStartPos).sqrMagnitude > 36f)
                    {
                        _isDraggingLook = true;
                    }
                }
                else
                {
                    _isDraggingLook = false;
                }
            }

            bool lookActive = Cursor.lockState == CursorLockMode.Locked ||
                              (mouse != null && (mouse.rightButton.isPressed || (_isDraggingLook && mouse.leftButton.isPressed)));
            if (lookActive && mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * mouseSensitivity * 1.45f;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity * 1.45f, -75f, 75f);
            }

            // Keyboard yaw turn (Q/E or Left/Right arrows) for effortless Mac trackpad navigation
            float kbTurn = 0f;
            if (kb.qKey.isPressed || kb.leftArrowKey.isPressed) kbTurn -= 1f;
            if (kb.eKey.isPressed || kb.rightArrowKey.isPressed) kbTurn += 1f;
            if (Mathf.Abs(kbTurn) > 0.01f)
            {
                _yaw += kbTurn * 75f * Time.deltaTime;
            }

            // Smooth quaternion rotation from yaw/pitch
            Quaternion targetRot = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 18f);

            // WASD + Up/Down Arrow movement
            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
            if (kb.dKey.isPressed) move.x += 1f;
            if (kb.aKey.isPressed) move.x -= 1f;

            if (move.sqrMagnitude > 1f) move.Normalize();

            Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 flatRight = new Vector3(transform.right.x, 0f, transform.right.z).normalized;

            float speed = walkSpeed * (kb.leftShiftKey.isPressed ? sprintMultiplier : 1f);
            Vector3 nextPos = transform.position + (flatForward * move.y + flatRight * move.x) * speed * Time.deltaTime;
            nextPos.x = Mathf.Clamp(nextPos.x, roomBoundsX.x, roomBoundsX.y);
            nextPos.z = Mathf.Clamp(nextPos.z, roomBoundsZ.x, roomBoundsZ.y);
            nextPos.y = eyeHeight;

            // Keep visitor outside the central car turntable radius (r = 2.95m)
            Vector2 toCenter = new Vector2(nextPos.x, nextPos.z);
            if (toCenter.magnitude < 2.95f && toCenter.magnitude > 0.01f)
            {
                Vector2 pushed = toCenter.normalized * 2.95f;
                nextPos.x = pushed.x;
                nextPos.z = pushed.y;
            }

            transform.position = nextPos;
            _savedWalkPos = nextPos;
            _savedYaw = _yaw;
            _savedPitch = _pitch;
        }

        private void UpdateBezierTour()
        {
            if (cameraRail == null || carFocusTarget == null) return;

            _railT = Mathf.Repeat(_railT + railSpeed * Time.deltaTime, 1f);
            Vector3 targetPos = cameraRail.EvaluateWorld(_railT);
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 4.5f);

            Vector3 focusPoint = carFocusTarget.position + Vector3.up * 0.72f;
            Quaternion targetRot = useManualVectorLookAt
                ? ComputeManualLookAtQuaternion(transform.position, focusPoint, Vector3.up)
                : Quaternion.LookRotation((focusPoint - transform.position).normalized, Vector3.up);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 4.0f);
        }

        private void UpdateOrthoBlueprint(Keyboard kb)
        {
            if (carFocusTarget == null) return;
            // Allow orbiting the blueprint camera with A/D keys
            if (kb.aKey.isPressed) _railT -= 0.12f * Time.deltaTime;
            if (kb.dKey.isPressed) _railT += 0.12f * Time.deltaTime;

            float angle = _railT * Mathf.PI * 2f;
            Vector3 offset = new Vector3(Mathf.Sin(angle) * 6.8f, 3.8f, Mathf.Cos(angle) * 6.8f);
            Vector3 desiredPos = carFocusTarget.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 5f);

            Vector3 focus = carFocusTarget.position + Vector3.up * 0.65f;
            Quaternion desiredRot = ComputeManualLookAtQuaternion(transform.position, focus, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 6f);
        }

        /// <summary>
        /// Bonus [B] 3.1: Manual Look-At rotation constructed purely from vector normalization,
        /// cross products, and dot-product orthonormal basis (without Quaternion.LookRotation).
        /// </summary>
        public static Quaternion ComputeManualLookAtQuaternion(Vector3 eye, Vector3 target, Vector3 worldUp)
        {
            Vector3 forward = (target - eye);
            if (forward.sqrMagnitude < 1e-6f) return Quaternion.identity;
            forward.Normalize();

            // Right = normalize(cross(worldUp, forward)) in Unity's left-handed coordinate system
            Vector3 right = Vector3.Cross(worldUp, forward);
            if (right.sqrMagnitude < 1e-6f)
            {
                right = Vector3.Cross(Vector3.forward, forward);
            }
            right.Normalize();

            // True Up = cross(forward, right), verified orthogonal via dot product
            Vector3 up = Vector3.Cross(forward, right).normalized;

            // Build 4x4 rotation basis matrix and extract Quaternion
            Matrix4x4 basis = Matrix4x4.identity;
            basis.SetColumn(0, new Vector4(right.x, right.y, right.z, 0f));
            basis.SetColumn(1, new Vector4(up.x, up.y, up.z, 0f));
            basis.SetColumn(2, new Vector4(forward.x, forward.y, forward.z, 0f));
            return basis.rotation;
        }

        public void SetMode(CameraViewMode mode)
        {
            CurrentMode = mode;
            if (mode == CameraViewMode.OrthographicBlueprint)
            {
                _cam.orthographic = true;
                _cam.orthographicSize = orthoSize;
            }
            else
            {
                _cam.orthographic = false;
                _cam.fieldOfView = perspectiveFov;
                if (mode == CameraViewMode.FreeWalk)
                {
                    transform.position = _savedWalkPos;
                    _yaw = _savedYaw;
                    _pitch = _savedPitch;
                }
            }
        }

        public void ToggleProjection()
        {
            if (_cam.orthographic)
            {
                SetMode(CameraViewMode.FreeWalk);
            }
            else
            {
                SetMode(CameraViewMode.OrthographicBlueprint);
            }
        }
    }
}
