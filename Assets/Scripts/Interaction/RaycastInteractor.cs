using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Showroom.Interaction
{
    /// <summary>
    /// Camera Physics.Raycast interaction system (Lecture 05 - Rendering).
    /// Casts a ray from the active camera center (or mouse cursor) to detect and interact
    /// with vehicle doors, headlights, paint panels, hologram pedestals, and physics props.
    /// </summary>
    public class RaycastInteractor : MonoBehaviour
    {
        public Camera targetCamera;
        public float maxDistance = 18f;
        public bool isActive = false;

        public string CurrentPrompt { get; private set; } = string.Empty;

        private CarShowroomInteractable _hovered;
        private Vector3 _lastHitPoint;
        private Vector3 _lastRayDir;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void Update()
        {
            if (!isActive || targetCamera == null)
            {
                CurrentPrompt = string.Empty;
                return;
            }

            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null) return;

            // Avoid clicking through UI buttons when cursor is unlocked
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            Ray ray = Cursor.lockState == CursorLockMode.Locked
                ? targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                : targetCamera.ScreenPointToRay(mouse.position.ReadValue());

            _hovered = null;
            CurrentPrompt = string.Empty;

            if (!overUI && Physics.Raycast(ray, out RaycastHit hit, maxDistance))
            {
                CarShowroomInteractable interactable = hit.collider.GetComponentInParent<CarShowroomInteractable>();
                if (interactable != null)
                {
                    _hovered = interactable;
                    _lastHitPoint = hit.point;
                    _lastRayDir = ray.direction;
                    CurrentPrompt = "[Left Click / E] " + interactable.promptLabel;
                }
            }

            // Trigger raycast interaction on short click release (so Left-Click Drag can rotate the camera smoothly on Mac!)
            bool triggerClick = mouse.leftButton.wasReleasedThisFrame && !overUI &&
                                (GetComponent<Showroom.CameraSystem.ShowroomCameraController>() == null ||
                                 !GetComponent<Showroom.CameraSystem.ShowroomCameraController>().IsMouseDragging);
            bool triggerKey = kb != null && kb.spaceKey.wasPressedThisFrame;

            if ((triggerClick || triggerKey) && _hovered != null)
            {
                _hovered.OnInteract(_lastHitPoint, _lastRayDir);
            }
        }
    }
}
