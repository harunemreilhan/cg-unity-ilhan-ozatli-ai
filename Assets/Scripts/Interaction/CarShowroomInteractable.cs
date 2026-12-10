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

    /// <summary>
    /// Central controller for interactive sports car showcase features:
    /// - Smooth Quaternion.Slerp door hinges (Left & Right)
    /// - Emissive headlights + real-time SpotLights
    /// - Custom HLSL CarPaint paint finish & shading mode switcher (Per-Pixel / Gouraud / Flat)
    /// - Custom HLSL Hologram/Dissolve visualization mode with animated dissolve sweep
    /// </summary>
    public class CarShowcaseController : MonoBehaviour
    {
        [Header("Car Parts")]
        public Transform leftDoorPivot;
        public Transform rightDoorPivot;
        public Renderer[] paintRenderers;
        public Renderer[] headlightRenderers;
        public Light[] headlightSpots;

        [Header("Materials")]
        public Material carPaintMaterial;
        public Material hologramMaterial;
        public Material headlightOnMat;
        public Material headlightOffMat;

        [Header("Linked Controllers")]
        public TurntableController turntable;
        public Animation risingPlatformAnim;

        [Header("Audio")]
        public AudioSource sfxSource;
        public AudioClip doorWhooshClip;
        public AudioClip switchChimeClip;
        public AudioClip clickClip;

        public bool LeftDoorOpen { get; private set; }
        public bool RightDoorOpen { get; private set; }
        public bool HeadlightsOn { get; private set; } = true;
        public bool HologramMode { get; private set; } = false;
        public int ShadingModeIndex { get; private set; } = 0; // 0=Per-Pixel, 1=Gouraud, 2=Flat

        private int _paintIndex = 0;
        private float _dissolveT = 0f;
        private Quaternion _leftClosedRot, _rightClosedRot;

        private readonly Color[] _paintPalette = new Color[]
        {
            new Color(0.78f, 0.06f, 0.10f), // Rosso Apex Crimson
            new Color(0.05f, 0.24f, 0.72f), // Monaco Sapphire Blue
            new Color(0.04f, 0.42f, 0.26f), // British Racing Emerald
            new Color(0.76f, 0.79f, 0.84f), // Liquid Titanium Silver
            new Color(0.86f, 0.56f, 0.06f), // Solar Amber Gold
        };

        private readonly string[] _paintNames = new string[]
        {
            "Rosso Crimson", "Monaco Sapphire", "Racing Emerald", "Liquid Silver", "Solar Gold"
        };

        public string CurrentPaintName => _paintNames[_paintIndex];
        public string CurrentShadingName => ShadingModeIndex == 0 ? "Per-Pixel Blinn-Phong" : (ShadingModeIndex == 1 ? "Gouraud (Per-Vertex)" : "Flat (ddx/ddy)");

        private void Start()
        {
            if (leftDoorPivot != null) _leftClosedRot = leftDoorPivot.localRotation;
            if (rightDoorPivot != null) _rightClosedRot = rightDoorPivot.localRotation;
            ApplyPaintColor();
            ApplyHeadlights();
        }

        private void Update()
        {
            // Smooth Quaternion.Slerp door animation (dihedral upward-outward supercar swing)
            if (leftDoorPivot != null)
            {
                Quaternion target = LeftDoorOpen
                    ? _leftClosedRot * Quaternion.Euler(0f, -58f, -18f)
                    : _leftClosedRot;
                leftDoorPivot.localRotation = Quaternion.Slerp(leftDoorPivot.localRotation, target, Time.deltaTime * 5.0f);
            }

            if (rightDoorPivot != null)
            {
                Quaternion target = RightDoorOpen
                    ? _rightClosedRot * Quaternion.Euler(0f, 58f, 18f)
                    : _rightClosedRot;
                rightDoorPivot.localRotation = Quaternion.Slerp(rightDoorPivot.localRotation, target, Time.deltaTime * 5.0f);
            }

            // Animate hologram dissolve sweep gently while active
            if (HologramMode && hologramMaterial != null)
            {
                _dissolveT += Time.deltaTime * 0.45f;
                float dissolveWave = Mathf.PingPong(_dissolveT, 0.55f);
                hologramMaterial.SetFloat("_DissolveAmount", dissolveWave);
            }
        }

        public void ExecuteAction(CarInteractAction action)
        {
            switch (action)
            {
                case CarInteractAction.ToggleLeftDoor:
                    LeftDoorOpen = !LeftDoorOpen;
                    PlayClip(doorWhooshClip);
                    break;
                case CarInteractAction.ToggleRightDoor:
                    RightDoorOpen = !RightDoorOpen;
                    PlayClip(doorWhooshClip);
                    break;
                case CarInteractAction.ToggleHeadlights:
                    HeadlightsOn = !HeadlightsOn;
                    ApplyHeadlights();
                    PlayClip(switchChimeClip);
                    break;
                case CarInteractAction.CyclePaintColor:
                    CyclePaint();
                    break;
                case CarInteractAction.ToggleHologramMode:
                    ToggleHologram();
                    break;
                case CarInteractAction.ToggleTurntable:
                    if (turntable != null) turntable.CycleSpeed();
                    PlayClip(clickClip);
                    break;
                case CarInteractAction.TriggerPlatform:
                    if (risingPlatformAnim != null)
                    {
                        risingPlatformAnim.Stop();
                        risingPlatformAnim.Play();
                    }
                    PlayClip(doorWhooshClip);
                    break;
            }
        }

        public void CyclePaint()
        {
            _paintIndex = (_paintIndex + 1) % _paintPalette.Length;
            if (HologramMode) ToggleHologram();
            ApplyPaintColor();
            PlayClip(clickClip);
        }

        public void ToggleHologram()
        {
            HologramMode = !HologramMode;
            _dissolveT = 0f;
            Material targetMat = HologramMode ? hologramMaterial : carPaintMaterial;
            if (paintRenderers != null && targetMat != null)
            {
                foreach (var r in paintRenderers)
                {
                    if (r != null) r.sharedMaterial = targetMat;
                }
            }
            PlayClip(switchChimeClip);
        }

        public void CycleShadingMode()
        {
            ShadingModeIndex = (ShadingModeIndex + 1) % 3;
            if (carPaintMaterial != null)
            {
                carPaintMaterial.SetFloat("_ShadingMode", ShadingModeIndex);
            }
            PlayClip(clickClip);
        }

        private void ApplyPaintColor()
        {
            if (carPaintMaterial != null)
            {
                Color c = _paintPalette[_paintIndex];
                carPaintMaterial.SetColor("_BaseColor", c);
                carPaintMaterial.SetColor("_FresnelColor", Color.Lerp(c, Color.white, 0.55f));
            }
        }

        private void ApplyHeadlights()
        {
            if (headlightSpots != null)
            {
                foreach (var l in headlightSpots)
                {
                    if (l != null) l.enabled = HeadlightsOn;
                }
            }
            if (headlightRenderers != null)
            {
                Material m = HeadlightsOn ? headlightOnMat : headlightOffMat;
                foreach (var r in headlightRenderers)
                {
                    if (r != null && m != null) r.sharedMaterial = m;
                }
            }
        }

        private void PlayClip(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }
    }
}
