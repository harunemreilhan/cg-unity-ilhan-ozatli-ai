using UnityEngine;
using Showroom.Transformations;

namespace Showroom.Interaction
{
    public enum CarInteractAction
    {
        ToggleLeftDoor,
        ToggleRightDoor,
        ToggleHeadlights,
        CyclePaintColor,
        ToggleHologramMode,
        ToggleTurntable,
        TriggerPlatform,
        KickPhysicsProp
    }

    /// <summary>
    /// Clickable target component detected via Physics.Raycast.
    /// </summary>
    public class CarShowroomInteractable : MonoBehaviour
    {
        public string promptLabel = "Interact";
        public CarInteractAction action;
        public CarShowcaseController controller;

        public void OnInteract(Vector3 hitPoint, Vector3 rayDir)
        {
            if (action == CarInteractAction.KickPhysicsProp)
            {
                Rigidbody rb = GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.AddForce((rayDir.normalized + Vector3.up * 0.45f) * 6.5f, ForceMode.Impulse);
                    rb.AddTorque(Random.insideUnitSphere * 4f, ForceMode.Impulse);
                }
                return;
            }

            if (controller != null)
            {
                controller.ExecuteAction(action);
            }
        }
    }
}
