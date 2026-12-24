using UnityEditor;
using UnityEngine;

namespace Rabbit_dev.RagdollWizard.Editor
{
    public partial class RagdollWizard
    {
        /// <summary>
        /// Creates a Physics layer and assigns to GameObject and all children
        /// </summary>
        /// <param name="gO">Root GameObject</param>
        private void SetUpAndAssignPhysicsLayer() {
            var layer = CreateAndGetPhysicsLayer();
            var gObjs = animator.gameObject.GetComponentsInChildren<Transform>(true);

            Physics.IgnoreLayerCollision(layer, layer, true); // remove collisions from physics matrix

            foreach (Transform child in gObjs) {
                child.gameObject.layer = layer;
            }
        }

        /// <summary>
        /// Creates Physics layer for current project using an open layer slot
        /// </summary>
        /// <returns> Layer position in project </returns>
        private int CreateAndGetPhysicsLayer() {
            string layerName = "Ragdoll";

            int existingLayer = LayerMask.NameToLayer(layerName);
            if (existingLayer != -1) return existingLayer;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return -1;

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            if (layersProp == null || !layersProp.isArray) return -1;

            // find the first empty user layer slot. 
            for (int i = 6; i <= 30; i++) {
                // layers 0–5 are built-in 6–30 are user-definable 
                SerializedProperty layerSlot = layersProp.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layerSlot.stringValue)) {
                    layerSlot.stringValue = layerName;
                    tagManager.ApplyModifiedProperties();
                    AssetDatabase.SaveAssets();
                    return i;
                }
            }

            return -1;
        }


        /// <summary>
        /// Set's up animator for a standard active ragdoll
        /// </summary>
        private void ConfigureAnimator() {
            if (!animator) return;

            animator.applyRootMotion = false;
            animator.animatePhysics = false;

            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void SetUpGlobalSolverSettings() {
            Physics.defaultSolverIterations = 24;
            Physics.defaultSolverVelocityIterations = 12;
        }
    }
}