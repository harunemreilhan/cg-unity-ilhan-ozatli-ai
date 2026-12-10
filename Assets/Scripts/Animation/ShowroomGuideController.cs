using UnityEngine;

namespace Showroom.AnimationSystem
{
    /// <summary>
    /// Controls the rigged Showroom Guide character (Lecture 06 - Animation & Simulation).
    /// Patrols gallery waypoints while smoothly blending Animator states (Idle -> Walk -> Run)
    /// and orienting smoothly using Quaternion.Slerp.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class ShowroomGuideController : MonoBehaviour
    {
        public Vector3[] waypoints = new Vector3[]
        {
            new Vector3(-5.5f, 0f, -5.5f),
            new Vector3( 5.5f, 0f, -5.5f),
            new Vector3( 5.5f, 0f,  5.5f),
            new Vector3(-5.5f, 0f,  5.5f)
        };

        public float walkSpeed = 1.65f;
        public float runSpeed = 3.4f;
        public float idleDuration = 2.6f;

        private Animator _animator;
        private int _currentWaypoint = 0;
        private float _idleTimer = 0f;
        private float _blendSpeed = 0f;
        private bool _sprintThisLeg = false;
        private static readonly int SpeedParam = Animator.StringToHash("Speed");

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length == 0) return;

            if (_idleTimer > 0f)
            {
                _idleTimer -= Time.deltaTime;
                _blendSpeed = Mathf.MoveTowards(_blendSpeed, 0f, Time.deltaTime * 2.5f);
                _animator.SetFloat(SpeedParam, _blendSpeed);

                // Gently turn toward the central sports car while greeting/idling
                Vector3 toCar = Vector3.zero - transform.position;
                toCar.y = 0f;
                if (toCar.sqrMagnitude > 0.01f)
                {
                    Quaternion lookCar = Quaternion.LookRotation(toCar.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookCar, Time.deltaTime * 3.0f);
                }
                return;
            }

            Vector3 target = waypoints[_currentWaypoint];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude < 0.35f)
            {
                _currentWaypoint = (_currentWaypoint + 1) % waypoints.Length;
                _sprintThisLeg = (_currentWaypoint % 2 == 1); // Alternate Walk and Run legs to showcase full Blend Tree!
                _idleTimer = idleDuration;
                return;
            }

            float targetMoveSpeed = _sprintThisLeg ? runSpeed : walkSpeed;
            float targetBlend = _sprintThisLeg ? 1.0f : 0.5f;

            _blendSpeed = Mathf.MoveTowards(_blendSpeed, targetBlend, Time.deltaTime * 2.2f);
            _animator.SetFloat(SpeedParam, _blendSpeed);

            Vector3 dir = toTarget.normalized;
            transform.position += dir * targetMoveSpeed * Time.deltaTime;

            Quaternion desiredRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * 6.0f);
        }
    }
}
