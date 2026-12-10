using UnityEngine;

namespace Showroom.PhysicsSim
{
    /// <summary>
    /// Interactive Rigidbody Physics Prop (Lecture 06 - Animation & Simulation).
    /// Demonstrates gravity, collisions (OnCollisionEnter), impulse reaction, audio feedback,
    /// and burst particle sparks upon impact.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class InteractivePhysicsProp : MonoBehaviour
    {
        public AudioSource sfxSource;
        public AudioClip impactClip;
        public ParticleSystem impactSparks;
        public Renderer glowRenderer;

        private float _flashTimer = 0f;
        private Color _baseColor = new Color(0.15f, 0.65f, 0.95f);

        private void Start()
        {
            if (glowRenderer != null && glowRenderer.material.HasProperty("_BaseColor"))
            {
                _baseColor = glowRenderer.material.GetColor("_BaseColor");
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (glowRenderer != null)
                {
                    Color c = Color.Lerp(_baseColor, Color.white, Mathf.Clamp01(_flashTimer * 3f));
                    if (glowRenderer.material.HasProperty("_BaseColor"))
                    {
                        glowRenderer.material.SetColor("_BaseColor", c);
                    }
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float strength = collision.relativeVelocity.magnitude;
            if (strength < 0.7f) return;

            _flashTimer = 0.35f;

            if (sfxSource != null && impactClip != null)
            {
                sfxSource.PlayOneShot(impactClip, Mathf.Clamp01(strength / 6f));
            }

            if (impactSparks != null && collision.contactCount > 0)
            {
                impactSparks.transform.position = collision.GetContact(0).point;
                impactSparks.Emit(14);
            }
        }
    }
}
