using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.UIElements;

namespace Rabbit_dev.RagdollWizard.Editor
{
    public partial class RagdollWizard : EditorWindow
    {
        [SerializeField] private VisualTreeAsset _uxmlTree;

        [SerializeField] private float _totalMass = 100f;

        [SerializeField] private int _springStrength = 25000;
        [SerializeField] private int _dampingStrength = 0;

        [SerializeField] private bool _assignBones = true;

        //[SerializeField] private bool _isHumanoid = true;
        [SerializeField] private bool _includePelvis = true;

        private Toggle _autoAssignToggle;
        private Toggle _includePelvisToggle;
        private ListView _bonesView;
        private ListView _nonHumanBonesView;
        private Button _makeRagdollButton;

        private SerializedObject _serializedWindow;

        [MenuItem("Tools/Active Ragdoll Wizard")]
        public static void ShowEditorWindow() {
            var window = GetWindow<RagdollWizard>();
            window.titleContent = new GUIContent("Ragdoll Wizard");
        }

        void CreateGUI() {
            _uxmlTree.CloneTree(rootVisualElement);

            _serializedWindow = new SerializedObject(this);

            ObjectField assignCharacterField = rootVisualElement.Q<ObjectField>("AssignCharacterField");
            assignCharacterField.BindProperty(_serializedWindow.FindProperty(nameof(animator)));
            assignCharacterField.RegisterValueChangedCallback(OnCharacterChanged);

            /*Toggle humanoid = rootVisualElement.Q<Toggle>("Humanoid");
            humanoid.BindProperty(_serializedWindow.FindProperty(nameof(_isHumanoid)));
            humanoid.RegisterValueChangedCallback(OnHumanoidChanged);*/

            _autoAssignToggle = rootVisualElement.Q<Toggle>("AutoAssignBones");
            _autoAssignToggle.BindProperty(_serializedWindow.FindProperty(nameof(_assignBones)));
            _autoAssignToggle.RegisterValueChangedCallback(OnAutoAssignChanged);

            _includePelvisToggle = rootVisualElement.Q<Toggle>("IncludePelvis");
            _includePelvisToggle.BindProperty(_serializedWindow.FindProperty(nameof(_includePelvis)));

            PropertyField totalMassField = rootVisualElement.Q<PropertyField>("TotalMassPropertyField");
            totalMassField.BindProperty(_serializedWindow.FindProperty(nameof(_totalMass)));

            PropertyField springStrengthField = rootVisualElement.Q<PropertyField>("SpringStrengthPropertyField");
            springStrengthField.BindProperty(_serializedWindow.FindProperty(nameof(_springStrength)));

            PropertyField dampingStrengthField = rootVisualElement.Q<PropertyField>("DampingStrengthPropertyField");
            dampingStrengthField.BindProperty(_serializedWindow.FindProperty(nameof(_dampingStrength)));

            BindBoneField("pelvis-field", nameof(pelvis));

            BindBoneField("left-thigh-field", nameof(leftThigh));
            BindBoneField("left-knee-field", nameof(leftKnee));
            BindBoneField("left-foot-field", nameof(leftFoot));

            BindBoneField("right-thigh-field", nameof(rightThigh));
            BindBoneField("right-knee-field", nameof(rightKnee));
            BindBoneField("right-foot-field", nameof(rightFoot));

            BindBoneField("left-shoulder-field", nameof(leftShoulder));
            BindBoneField("left-elbow-field", nameof(leftElbow));
            BindBoneField("left-arm-field", nameof(leftArm));
            BindBoneField("left-hand-field", nameof(leftHand));

            BindBoneField("right-shoulder-field", nameof(rightShoulder));
            BindBoneField("right-elbow-field", nameof(rightElbow));
            BindBoneField("right-arm-field", nameof(rightArm));
            BindBoneField("right-hand-field", nameof(rightHand));

            BindBoneField("spine-field", nameof(spine));
            BindBoneField("chest-field", nameof(chest));
            BindBoneField("upper-chest-field", nameof(upperChest));
            BindBoneField("neck-field", nameof(neck));
            BindBoneField("head-field", nameof(head));

            _makeRagdollButton = rootVisualElement.Q<Button>("MakeRagdollButton");
            _makeRagdollButton.clicked += MakeActiveRagdoll;

            OnWizardUpdate();
        }

        private void OnDisable() {
            if (_makeRagdollButton != null) {
                _makeRagdollButton.clicked -= MakeActiveRagdoll;
            }
        }

        private void MakeActiveRagdoll() {
            if (animator == null) {
                Debug.LogWarningFormat("Assign Character - is EMPTY, cannot make nothing an Active Ragdoll XD");
                return;
            }

            SetUpRagdollAnimator(!animator.gameObject.TryGetComponent(out RagdollAnimator ragdollAnimator)
                ? animator.gameObject.AddComponent<RagdollAnimator>()
                : ragdollAnimator);


            OnWizardCreate();
        }

        private void SetUpRagdollAnimator(RagdollAnimator ragdollAnimator) {
            ragdollAnimator.RotationSpring = _springStrength;
            ragdollAnimator.RotationDamper = _dampingStrength;
        }

        private void OnCharacterChanged(ChangeEvent<UnityEngine.Object> evt) {
            if (animator == null) return;
            AssignBonesWithContext();
        }

        private void OnHumanoidChanged(ChangeEvent<bool> evt) {
            if (animator == null) return;
            AssignBonesWithContext();
        }

        private void OnAutoAssignChanged(ChangeEvent<bool> evt) {
            if (animator == null) return;
            AssignBonesWithContext();
        }

        private void AssignBonesWithContext() {
            if (animator == null) return;
            AutoAssignTransforms();
        }

        private void BindBoneField(string fieldName, string propertyName) {
            ObjectField field = rootVisualElement.Q<ObjectField>(fieldName);

            if (field == null) {
                Debug.LogWarning($"Could not find ObjectField: {fieldName}");
                return;
            }

            field.objectType = typeof(Transform);

            SerializedProperty property = _serializedWindow.FindProperty(propertyName);

            if (property != null)
                field.BindProperty(property);
            else
                Debug.LogWarning($"Could not find serialized property: {propertyName}");
        }
    }
}
