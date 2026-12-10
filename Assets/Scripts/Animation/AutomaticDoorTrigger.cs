using UnityEngine;

namespace Showroom.AnimationSystem
{
    /// <summary>
    /// Physics Trigger Zone (OnTriggerEnter / OnTriggerExit) driving the non-linear keyframe
    /// animation of the automatic sliding glass showroom entrance doors.
    /// </summary>
    public class AutomaticDoorTrigger : MonoBehaviour
    {
        public Animation doorAnimation;
        public string openClipName = "GlassDoor_Open";
        public string closeClipName = "GlassDoor_Close";
        public AudioSource audioSource;
        public AudioClip doorWhoosh;

        private bool _isOpen = false;

        private void OnTriggerEnter(Collider other)
        {
            if (_isOpen) return;
            _isOpen = true;
            if (doorAnimation != null && doorAnimation[openClipName] != null)
            {
                doorAnimation.Play(openClipName);
            }
            if (audioSource != null && doorWhoosh != null)
            {
                audioSource.PlayOneShot(doorWhoosh, 0.7f);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_isOpen) return;
            _isOpen = false;
            if (doorAnimation != null && doorAnimation[closeClipName] != null)
            {
                doorAnimation.Play(closeClipName);
            }
            if (audioSource != null && doorWhoosh != null)
            {
                audioSource.PlayOneShot(doorWhoosh, 0.55f);
            }
        }
    }
}
