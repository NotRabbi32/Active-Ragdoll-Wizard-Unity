using System;
using System.Collections;
using UnityEngine;

namespace Rabbit_dev.RagdollWizard.Editor
{
    public partial class RagdollWizard
    {
        //==============================================================================
        //
        //                  I have NO IDEA HOW TF THIS WORKS!!!
        //          Got it from the default ragdoll builder that Unity has...
        //              Just kinda works lol, so I made use of it!
        //
        //==============================================================================

        public string helpString { get; set; } = "Set up your ragdoll by assigning bones and ensuring a T-pose.";
        public string errorString { get; set; } = "";
        public bool isValid { get; set; } = true;

        public bool flipForward = false;

        void OnWizardUpdate() {
            errorString = CheckConsistency();
            CalculateAxes();

            if (errorString.Length != 0) {
                helpString =
                    "Drag Animator component to auto-fill all the ragdoll bones.\nOtherwise, manually drag all bones from the hierarchy into their slots.\nMake sure your character is in T-Pose.";
                isValid = false;
            }
            else {
                helpString =
                    "Make sure your character is in T-Stand.\nMake sure the blue axis faces in the same direction the character is looking.\nUse flipForward to flip the direction.";
                isValid = true;
            }
        }

        string CheckConsistency() {
            PrepareBones();
            Hashtable map = new Hashtable();
            foreach (BoneInfo bone in bones) {
                if (bone.anchor) {
                    if (map[bone.anchor] != null) {
                        BoneInfo oldBone = (BoneInfo)map[bone.anchor];
                        return String.Format("{0} and {1} may not be assigned to the same bone.", bone.name,
                            oldBone.name);
                    }

                    map[bone.anchor] = bone;
                }
            }

            foreach (BoneInfo bone in bones) {
                if (bone.anchor == null)
                    return String.Format("{0} has not been assigned yet.\n", bone.name);
            }

            return "";
        }

        void CalculateAxes() {
            if (head != null && pelvis != null)
                up = CalculateDirectionAxis(pelvis.InverseTransformPoint(head.position));
            if (rightElbow != null && pelvis != null) {
                Vector3 removed, temp;
                DecomposeVector(out temp, out removed, pelvis.InverseTransformPoint(rightElbow.position), up);
                right = CalculateDirectionAxis(removed);
            }

            forward = Vector3.Cross(right, up);
            if (flipForward)
                forward = -forward;
        }

        void CalculateDirection(Vector3 point, out int direction, out float distance) {
            // Calculate longest axis
            direction = 0;
            if (Mathf.Abs(point[1]) > Mathf.Abs(point[0]))
                direction = 1;
            if (Mathf.Abs(point[2]) > Mathf.Abs(point[direction]))
                direction = 2;

            distance = point[direction];
        }

        Vector3 CalculateDirectionAxis(Vector3 point) {
            int direction = 0;
            float distance;
            CalculateDirection(point, out direction, out distance);
            Vector3 axis = Vector3.zero;
            if (distance > 0)
                axis[direction] = 1.0F;
            else
                axis[direction] = -1.0F;
            return axis;
        }

        // Isolating a bone's primary or secondary axis relative to a parent joint's primary axis.
        void DecomposeVector(out Vector3 normalCompo, out Vector3 tangentCompo, Vector3 outwardDir,
            Vector3 outwardNormal) {
            outwardNormal = outwardNormal.normalized;
            normalCompo = outwardNormal * Vector3.Dot(outwardDir, outwardNormal);
            tangentCompo = outwardDir - normalCompo;
        }
    }
}
