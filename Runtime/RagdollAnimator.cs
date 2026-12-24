using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rabbit_dev.RagdollWizard
{
    public class RagdollAnimator : MonoBehaviour
    {
        [SerializeField] private RagdollType ragdollType = RagdollType.PhysicsOnly;

        [SerializeField] private bool ragdoll = false;
        [SerializeField] private float rotationSpring = 30000f;
        [SerializeField] private float rotationDamper = 0f;
        [SerializeField] private float maximumForce = Mathf.Infinity;

        private Transform[] _bones;

        private Dictionary<Transform, ConfigurableJoint> _configurableJoints = new();
        private Dictionary<Transform, Quaternion> _initialRotations = new();
        private Dictionary<Transform, Quaternion> _preAnimatedRotations = new();
        private Dictionary<Transform, Vector3> _preAnimatedPositions = new();
        private Dictionary<Transform, Quaternion> _postAnimatedRotations = new();

        private List<ConfigurableJoint> _joints = new();

        private Animator _animator;

        /// <summary>
        /// Ragdolls the character
        /// </summary>
        public bool Ragdoll {
            get => ragdoll;
            set {
                ragdoll = value;
                RagdollCharacter();
            }
        }

        /// <summary>
        /// Uses to update the rotational spring of all joints on Ragdoll 
        /// </summary>
        public float RotationSpring {
            get => rotationSpring;
            set {
                if (Mathf.Approximately(rotationSpring, value)) return;
                rotationSpring = value;
                ApplyStrengthToAllJoints();
            }
        }

        /// <summary>
        /// Uses to update the rotational damper of all joints on Ragdoll 
        /// </summary>
        public float RotationDamper {
            get => rotationDamper;
            set {
                if (Mathf.Approximately(rotationDamper, value)) return;
                rotationDamper = value;
                ApplyStrengthToAllJoints();
            }
        }

        private void OnValidate() {
            if (!Application.isPlaying || _joints == null || _joints.Count == 0) return;
            ApplyStrengthToAllJoints();
            RagdollCharacter();
        }

        private void Start() {
            _animator = GetComponent<Animator>();
            _joints = GetComponentsInChildren<ConfigurableJoint>(true).ToList();

            ApplyStrengthToAllJoints();

            _bones = transform.GetComponentsInChildren<Transform>();

            for (int i = 0; i < _bones.Length; i++) {
                if (_bones[i].TryGetComponent(out ConfigurableJoint configurableJoint)) {
                    _configurableJoints[_bones[i]] = configurableJoint;
                    _initialRotations[_bones[i]] = _bones[i].localRotation;
                }
            }
        }

        void Update() {
            //cache bone rotation before animation
            for (int i = 0; i < _bones.Length; i++) {
                _preAnimatedRotations[_bones[i]] = _bones[i].localRotation;
                _preAnimatedPositions[_bones[i]] = _bones[i].position;
            }
        }

        private void LateUpdate() {
            if (ragdoll) return;
            
            //cache bone rotation post animation
            for (int i = 0; i < _bones.Length; i++) {
                _postAnimatedRotations[_bones[i]] = _bones[i].localRotation;
            }

            switch (ragdollType) {
                case RagdollType.AnimationOnly:
                    //drives Ragdoll using animation basically a normal character
                    //here in case u wanna switch between I guess...
                    break;
                case RagdollType.PhysicsOnly:
                    //revert animated movement on all bones
                    for (int i = 0; i < _bones.Length; i++) {
                        _bones[i].localRotation = _preAnimatedRotations[_bones[i]];
                        _bones[i].position = _preAnimatedPositions[_bones[i]];
                    }

                    //apply physics rotation - (lol not required during fixed update because it is only setting target rotation not preforming it)
                    foreach (var bone in _configurableJoints.Keys) {
                        _configurableJoints[bone]
                            .SetTargetRotationLocal(_postAnimatedRotations[bone], _initialRotations[bone]);
                    }

                    break;
                //TODO: handle Physics and Animation together (basically anything wt out a joint is handled by animation)
            }
        }

        private void RagdollCharacter() {
            if (ragdoll) {
                _animator.enabled = false;
                return;
            }

            _animator.enabled = true;
        }

        private void ApplyStrengthToAllJoints() {
            JointDrive drive = new JointDrive {
                positionSpring = rotationSpring,
                positionDamper = rotationDamper,
                maximumForce = maximumForce
            };

            foreach (var joint in _joints) {
                if (joint == null) continue;
                joint.slerpDrive = drive;
            }
        }
    }

    public enum RagdollType
    {
        AnimationOnly,

        //PhysicsAndAnimation,
        PhysicsOnly
    }
}
