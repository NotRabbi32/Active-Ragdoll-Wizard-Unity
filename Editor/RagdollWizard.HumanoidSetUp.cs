using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


namespace Rabbit_dev.RagdollWizard.Editor
{
    public partial class RagdollWizard
    {
        public Animator animator;

        [SerializeField] private Transform pelvis;
        [SerializeField] private Transform leftThigh, leftKnee, leftFoot;
        [SerializeField] private Transform rightThigh, rightKnee, rightFoot;
        [SerializeField] private Transform leftShoulder, leftArm, leftElbow, leftHand;
        [SerializeField] private Transform rightShoulder, rightArm, rightElbow, rightHand;
        [SerializeField] private Transform spine, chest, upperChest, neck, head;

        Vector3 right = Vector3.right;
        Vector3 up = Vector3.up;
        Vector3 forward = Vector3.forward;

        Vector3 worldRight = Vector3.right;
        Vector3 worldUp = Vector3.up;
        Vector3 worldForward = Vector3.forward;

        List<BoneInfo> bones;
        BoneInfo rootBone;

        private readonly Dictionary<string, HumanBodyBones> boneMapping = new() {
            { "Pelvis", HumanBodyBones.Hips },
            { "Left Thigh", HumanBodyBones.LeftUpperLeg },
            { "Left Knee", HumanBodyBones.LeftLowerLeg },
            { "Left Foot", HumanBodyBones.LeftFoot },
            { "Right Thigh", HumanBodyBones.RightUpperLeg },
            { "Right Knee", HumanBodyBones.RightLowerLeg },
            { "Right Foot", HumanBodyBones.RightFoot },
            { "Left Shoulder", HumanBodyBones.LeftShoulder },
            { "Left Arm", HumanBodyBones.LeftUpperArm },
            { "Left Elbow", HumanBodyBones.LeftLowerArm },
            { "Left Hand", HumanBodyBones.LeftHand },
            { "Right Shoulder", HumanBodyBones.RightShoulder },
            { "Right Arm", HumanBodyBones.RightUpperArm },
            { "Right Elbow", HumanBodyBones.RightLowerArm },
            { "Right Hand", HumanBodyBones.RightHand },
            { "Spine", HumanBodyBones.Spine },
            { "Chest", HumanBodyBones.Chest },
            { "Upper Chest", HumanBodyBones.UpperChest },
            { "Neck", HumanBodyBones.Neck },
            { "Head", HumanBodyBones.Head }
        };

        class BoneInfo
        {
            public string name;

            public Transform anchor;
            public ConfigurableJoint joint;
            public BoneInfo parent;

            public float minLimit;
            public float maxLimit;
            public float swingLimit;

            public Vector3 axis;
            public Vector3 normalAxis;

            public float radiusScale;
            public Type colliderType;

            public List<BoneInfo> children = new();
            public float density;
            public float summedMass; // The mass of this and all children bodies
        }

        void OnWizardCreate() {
            PrepareBones();

            Cleanup();
            BuildCapsules();
            BuildBoxes();
            AddSpine();
            AddHeadCollider();

            BuildBodies();
            BuildJoints();
            //CalculateMass();
            CalculateHumanoidMass();

            SetUpAndAssignPhysicsLayer();
            ConfigureAnimator();
            SetUpGlobalSolverSettings(); // TODO: only needs to be called once
        }

        /// <summary>
        /// Remove existing components that would clash with script
        /// </summary>
        void Cleanup() {
            foreach (BoneInfo bone in bones) {
                if (!bone.anchor)
                    continue;

                Component[] joints = bone.anchor.GetComponentsInChildren(typeof(Joint));
                foreach (Joint joint in joints)
                    Undo.DestroyObjectImmediate(joint);

                Component[] bodies = bone.anchor.GetComponentsInChildren(typeof(Rigidbody));
                foreach (Rigidbody body in bodies)
                    Undo.DestroyObjectImmediate(body);

                Component[] colliders = bone.anchor.GetComponentsInChildren(typeof(Collider));
                foreach (Collider collider in colliders)
                    Undo.DestroyObjectImmediate(collider);
            }
        }

        void Clear() {
            pelvis = null;
            leftThigh = null;
            leftKnee = null;
            leftFoot = null;
            rightThigh = null;
            rightKnee = null;
            rightFoot = null;
            leftShoulder = null;
            leftArm = null;
            leftElbow = null;
            leftHand = null;
            rightShoulder = null;
            rightArm = null;
            rightElbow = null;
            rightHand = null;
            spine = null;
            chest = null;
            upperChest = null;
            neck = null;
            head = null;
        }

        void AutoAssignTransforms() {
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman) {
                Debug.LogError("Animator or Humanoid Avatar is missing!");
                return;
            }

            Clear(); // clearing all bones

            foreach (var bonePair in boneMapping) {
                Transform boneTransform = animator.GetBoneTransform(bonePair.Value);
                if (boneTransform != null) {
                    switch (bonePair.Key) {
                        case "Pelvis": pelvis = boneTransform; break;
                        case "Left Thigh": leftThigh = boneTransform; break;
                        case "Left Knee": leftKnee = boneTransform; break;
                        case "Left Foot": leftFoot = boneTransform; break;
                        case "Right Thigh": rightThigh = boneTransform; break;
                        case "Right Knee": rightKnee = boneTransform; break;
                        case "Right Foot": rightFoot = boneTransform; break;
                        case "Left Shoulder": leftShoulder = boneTransform; break;
                        case "Left Arm": leftArm = boneTransform; break;
                        case "Left Elbow": leftElbow = boneTransform; break;
                        case "Left Hand": leftHand = boneTransform; break;
                        case "Right Shoulder": rightShoulder = boneTransform; break;
                        case "Right Arm": rightArm = boneTransform; break;
                        case "Right Elbow": rightElbow = boneTransform; break;
                        case "Right Hand": rightHand = boneTransform; break;
                        case "Spine": spine = boneTransform; break;
                        case "Chest": chest = boneTransform; break;
                        case "Upper Chest": upperChest = boneTransform; break;
                        case "Neck": neck = boneTransform; break;
                        case "Head": head = boneTransform; break;
                    }
                }
                else {
                    Debug.LogWarning($"Bone '{bonePair.Key}' not found in Avatar.");
                }
            }
        }

        void PrepareBones() {
            if (pelvis) {
                worldRight = pelvis.TransformDirection(right);
                worldUp = pelvis.TransformDirection(up);
                worldForward = pelvis.TransformDirection(forward);
            }


            bones = new();

            rootBone = new BoneInfo();
            rootBone.name = "Pelvis";
            rootBone.anchor = pelvis;
            rootBone.parent = null;
            rootBone.density = 2.5F;
            bones.Add(rootBone);

            AddMirroredJoint("Thigh", leftThigh, rightThigh, "Pelvis", worldRight, worldForward, -20, 70, 30,
                typeof(CapsuleCollider), 0.3F, 1.5F);
            AddMirroredJoint("Knee", leftKnee, rightKnee, "Thigh", worldRight, worldForward, -80, 0, 0,
                typeof(CapsuleCollider), 0.25F, 1.5F);
            AddMirroredJoint("Foot", leftFoot, rightFoot, "Knee", worldRight, worldForward, -80, 0, 0,
                typeof(BoxCollider), 0.25F, 1F);

            AddJoint("Spine", spine, "Pelvis", worldRight, worldForward, -20, 20, 10, null, 1, 2.5F);
            AddJoint("Chest", chest, "Spine", worldRight, worldForward, -20, 20, 10, null, 1, 2.5F);
            AddJoint("Upper Chest", upperChest, "Chest", worldRight, worldForward, -20, 20, 10, null, 1, 2.5F);
            AddJoint("Neck", neck, "Upper Chest", worldRight, worldForward, -20, 20, 10, null, 1, 2.5F);

            AddMirroredJoint("Shoulder", leftShoulder, rightShoulder, "Upper Chest", worldUp, worldForward, -70, 10, 50,
                typeof(CapsuleCollider), 0.25F, 1.0F);
            AddMirroredJoint("Arm", leftArm, rightArm, "Shoulder", worldUp, worldForward, -70, 10, 90,
                typeof(CapsuleCollider), 0.20F, 1.0F);
            AddMirroredJoint("Elbow", leftElbow, rightElbow, "Arm", worldForward, worldUp, -90, 0, 0,
                typeof(CapsuleCollider), 0.15F, 1.0F);
            AddMirroredJoint("Hand", leftHand, rightHand, "Elbow", worldForward, worldUp, -90, 0, 0,
                typeof(BoxCollider), 0.15F, 1.0F);

            AddJoint("Head", head, "Neck", worldRight, worldForward, -40, 25, 25, null, 1, 1.0F);
        }

        void AddJoint(string name, Transform anchor, string parent, Vector3 worldTwistAxis, Vector3 worldSwingAxis,
            float minLimit, float maxLimit, float swingLimit, Type colliderType, float radiusScale, float density) {
            BoneInfo bone = new BoneInfo();
            bone.name = name;
            bone.anchor = anchor;
            bone.axis = worldTwistAxis;
            bone.normalAxis = worldSwingAxis;
            bone.minLimit = minLimit;
            bone.maxLimit = maxLimit;
            bone.swingLimit = swingLimit;
            bone.density = density;
            bone.colliderType = colliderType;
            bone.radiusScale = radiusScale;

            if (FindBone(parent) != null)
                bone.parent = FindBone(parent);
            else if (name.StartsWith("Left"))
                bone.parent = FindBone("Left " + parent);
            else if (name.StartsWith("Right"))
                bone.parent = FindBone("Right " + parent);

            if (bone.parent == null) {
                Debug.LogError($"Could not find parent '{parent}' for bone '{name}'");
                return;
            }


            bone.parent.children.Add(bone);
            bones.Add(bone);
        }

        void AddMirroredJoint(string name, Transform leftAnchor, Transform rightAnchor, string parent,
            Vector3 worldTwistAxis, Vector3 worldSwingAxis, float minLimit, float maxLimit, float swingLimit,
            Type colliderType, float radiusScale, float density) {
            AddJoint("Left " + name, leftAnchor, parent, worldTwistAxis, worldSwingAxis, minLimit, maxLimit, swingLimit,
                colliderType, radiusScale, density);
            AddJoint("Right " + name, rightAnchor, parent, worldTwistAxis, worldSwingAxis, minLimit, maxLimit,
                swingLimit, colliderType, radiusScale, density);
        }

        BoneInfo FindBone(string name) {
            foreach (BoneInfo bone in bones) {
                if (bone.name == name)
                    return bone;
            }

            return null;
        }

        void BuildCapsules() {
            foreach (BoneInfo bone in bones) {
                if (bone.colliderType != typeof(CapsuleCollider))
                    continue;

                int direction;
                float distance;
                if (bone.children.Count == 1) {
                    BoneInfo childBone = (BoneInfo)bone.children[0];
                    Vector3 endPoint = childBone.anchor.position;
                    CalculateDirection(bone.anchor.InverseTransformPoint(endPoint), out direction, out distance);
                }
                else {
                    Vector3 endPoint = (bone.anchor.position - bone.parent.anchor.position) + bone.anchor.position;
                    CalculateDirection(bone.anchor.InverseTransformPoint(endPoint), out direction, out distance);

                    if (bone.anchor.GetComponentsInChildren(typeof(Transform)).Length > 1) {
                        Bounds bounds = new Bounds();
                        foreach (Transform child in bone.anchor.GetComponentsInChildren(typeof(Transform))) {
                            bounds.Encapsulate(bone.anchor.InverseTransformPoint(child.position));
                        }

                        distance = distance > 0 ? bounds.max[direction] : bounds.min[direction];
                    }
                }

                CapsuleCollider collider = Undo.AddComponent<CapsuleCollider>(bone.anchor.gameObject);
                collider.direction = direction;

                Vector3 center = Vector3.zero;
                center[direction] = distance * 0.5F;
                collider.center = center;
                collider.height = Mathf.Abs(distance);
                collider.radius = Mathf.Abs(distance * bone.radiusScale);
            }
        }

        void BuildBoxes() {
            foreach (BoneInfo bone in bones) {
                if (bone.colliderType != typeof(BoxCollider))
                    continue;

                BoxCollider collider = Undo.AddComponent<BoxCollider>(bone.anchor.gameObject);

                Vector3 boxSize = new Vector3(0.1f, 0.2f, 0.05f);
                collider.size = boxSize;

                Vector3 center = new Vector3(0, collider.size.y * 0.5f, 0);
                collider.center = center;
            }
        }

        void AddHeadCollider() {
            if (head.GetComponent<Collider>())
                Undo.DestroyObjectImmediate(head.GetComponent<Collider>());

            float radius = Vector3.Distance(leftArm.transform.position, rightArm.transform.position);
            radius /= 4;

            SphereCollider sphere = Undo.AddComponent<SphereCollider>(head.gameObject);
            sphere.radius = radius;
            Vector3 center = Vector3.zero;

            int direction;
            float distance;
            CalculateDirection(head.InverseTransformPoint(pelvis.position), out direction, out distance);
            if (distance > 0)
                center[direction] = -radius;
            else
                center[direction] = radius;
            sphere.center = center;
        }

        private void AddSpine() {
            foreach (BoneInfo bone in bones) {

                if (bone.name is not ("Pelvis" or "Spine" or "Chest" or "Upper Chest" or "Neck"))
                    continue;

                CapsuleCollider capsule = Undo.AddComponent<CapsuleCollider>(bone.anchor.gameObject);
                // 0 = X-Axis 1 = Y-Axis 2 = Z-Axis
                capsule.direction = 0;

                float length = 0f;

                if (bone.parent != null)
                    length = Vector3.Distance(capsule.transform.position, capsule.transform.parent.position);
                if (capsule.transform.childCount > 0)
                    length = Vector3.Distance(capsule.transform.position, capsule.transform.GetChild(0).position);

                if (bone.name == "Neck") {
                    capsule.radius = length * 0.5f;
                    capsule.height = length * 0.5f;
                    capsule.center = new Vector3(0, 0, 0);
                    continue;
                }

                capsule.radius = length * 0.5f;
                capsule.height = length * 2f;
                capsule.center = new Vector3(0, 0, 0); //length * 0.5f, 0); 
            }
        }


        void BuildBodies() {
            foreach (BoneInfo bone in bones) {
                Undo.AddComponent<Rigidbody>(bone.anchor.gameObject);
                bone.anchor.GetComponent<Rigidbody>().mass = bone.density;
            }
        }

        void BuildJoints() {
            foreach (BoneInfo bone in bones) {
                //skips adding joint to hips
                if (!_includePelvis) {
                    if (bone.parent == null) continue;
                }

                ConfigurableJoint joint = Undo.AddComponent<ConfigurableJoint>(bone.anchor.gameObject);
                bone.joint = joint;

                if (bone.parent == null) {
                    joint.xMotion = ConfigurableJointMotion.Free;
                    joint.yMotion = ConfigurableJointMotion.Free;
                    joint.zMotion = ConfigurableJointMotion.Free;

                    joint.angularXMotion = ConfigurableJointMotion.Free;
                    joint.angularYMotion = ConfigurableJointMotion.Free;
                    joint.angularZMotion = ConfigurableJointMotion.Free;

                    continue; // skip setting limits for hip bc it's free lol
                }

                // setup axis
                joint.axis = CalculateDirectionAxis(bone.anchor.InverseTransformDirection(bone.axis));
                joint.secondaryAxis = CalculateDirectionAxis(bone.anchor.InverseTransformDirection(bone.normalAxis));
                joint.anchor = Vector3.zero;

                joint.xMotion = ConfigurableJointMotion.Locked;
                joint.yMotion = ConfigurableJointMotion.Locked;
                joint.zMotion = ConfigurableJointMotion.Locked;

                joint.angularXMotion = ConfigurableJointMotion.Limited;
                joint.angularYMotion = ConfigurableJointMotion.Limited;
                joint.angularZMotion = ConfigurableJointMotion.Locked;

                // moved so connected only if parent is not null
                joint.connectedBody = bone.parent.anchor.GetComponent<Rigidbody>();

                joint.enablePreprocessing = false;

                // setup limits
                SoftJointLimit limit = new SoftJointLimit();
                limit.contactDistance = 0; // default to zero, which automatically sets contact distance.

                limit.limit = bone.minLimit;
                joint.lowAngularXLimit = limit;

                limit.limit = bone.maxLimit;
                joint.highAngularXLimit = limit;

                limit.limit = bone.swingLimit;
                joint.angularYLimit = limit;

                limit.limit = 0;
                joint.angularZLimit =
                    limit; // i believe it's the same as setting the angularZMotion to locked (it's here just in case)

                //set up drive mode & strength settings
                joint.rotationDriveMode = RotationDriveMode.Slerp;
                JointDrive slerpDrive = new JointDrive {
                    positionSpring = _springStrength,
                    positionDamper = _dampingStrength,
                    maximumForce = Mathf.Infinity
                };
                joint.slerpDrive = slerpDrive;
            }
        }

        private void CalculateHumanoidMass() {

            foreach (var bone in bones) {
                if (bone.anchor == null)
                    continue;

                float percent = bone.name switch {
                    "Head" => 5.5f,
                    "Neck" => 2.5f,
                    "Upper Chest" => 10.0f,
                    "Chest" => 11.0f,
                    "Spine" => 10.0f,
                    "Pelvis" => 16.0f,
                    "Left Shoulder" or "Right Shoulder" => 2.0f,
                    "Left Arm" or "Right Arm" => 3.0f,
                    "Left Elbow" or "Right Elbow" => 2.0f,
                    "Left Hand" or "Right Hand" => 1.5f,
                    "Left Thigh" or "Right Thigh" => 8.0f,
                    "Left Knee" or "Right Knee" => 4.0f,
                    "Left Foot" or "Right Foot" => 2.0f,
                    _ => 1.0f
                };

                float calcMass = _totalMass * (percent / 100f);
                bone.anchor.GetComponent<Rigidbody>().mass = calcMass;
            }

            //var updatedMass = 0f;
            //foreach (Rigidbody rigidbody in animator.gameObject.GetComponentsInChildren<Rigidbody>()) {
            //    updatedMass += rigidbody.mass;
            //}
            //Debug.Log($"Total Ragdoll mass is: {updatedMass}")
        }
    }
}
