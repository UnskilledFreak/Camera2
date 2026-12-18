using System;
using Camera2.HarmonyPatches;
using System.Reflection;
using Camera2.Configuration;
using Camera2.Enums;
using Camera2.Utils;
using HarmonyLib;
using TMPro;
using UnityEngine;
using VRUIControls;
using CameraType = Camera2.Enums.CameraType;

namespace Camera2.Behaviours
{
    internal class CamPositioner : MonoBehaviour
    {
        private static readonly FieldInfo VrPointerField = AccessTools.Field(typeof(VRInputModule), "_vrPointer");

        private const float MinMagnitude = .25f;
        private const float ThumbstickRotationSpeed = 45f;
        private const float TooltipOffset = .2f;
        private const float TooltipFontSize = .5f;

        private static VRController controller;
        private static Cam2 grabbedCamera;
        private static Vector3 grabStartPos;
        private static Quaternion grabStartRot;
        private static bool isGrabbingCam;
        private static CameraTransformChangeType _cameraTransformChangeType = CameraTransformChangeType.PushPull;
        private static bool _wasPrimaryPressed;
        private static bool _wasSecondaryPressed;
        private static Quaternion _grabWorldRot;
        private static TextMeshPro _tooltipText;

        public void Awake()
        {
            DontDestroyOnLoad(gameObject);

            var tooltipObject = new GameObject("Cam2_PositionerTooltip");
            DontDestroyOnLoad(tooltipObject);
            
            _tooltipText = tooltipObject.AddComponent<TextMeshPro>();
            _tooltipText.rectTransform.pivot = new Vector2(0f, .5f);
            _tooltipText.rectTransform.sizeDelta = new Vector2(.8f, .2f);
            _tooltipText.fontSize = TooltipFontSize;
            _tooltipText.alignment = TextAlignmentOptions.Left;
            _tooltipText.color = Color.white;
            _tooltipText.outlineColor = Color.black;
            
            tooltipObject.SetActive(false);
        }

        public static void BeingDragCamera(Cam2 camera, VRInputModule inputModule)
        {
            if (isGrabbingCam)
            {
                FinishCameraMove();
            }

            controller = GetPointingController(inputModule);

            if (controller == null)
            {
                return;
            }

#if DEBUG
            camera.LogInfo($"grabbed by {controller.name} at {controller.transform.position}, fpfc: {HookFPFCToggle.isInFPFC}");
#endif

            grabbedCamera = camera;
            isGrabbingCam = true;
            _tooltipText.gameObject.SetActive(true);
            UpdateTooltipText();

            grabbedCamera.BaseToWorldPose(out var worldPosition, out var worldRotation);

            grabStartPos = controller.transform.InverseTransformPoint(worldPosition);
            grabStartRot = Quaternion.Inverse(controller.rotation) * worldRotation;

            _cameraTransformChangeType = CameraTransformChangeType.PushPull;
            _wasPrimaryPressed = ControllerUtils.IsPrimaryPressed(controller.node);
            _wasSecondaryPressed = ControllerUtils.IsSecondaryPressed(controller.node);

            grabbedCamera.WorldCam.SetPreviewPositionAndSize(false);
        }

        private static VRController GetPointingController(VRInputModule inputModule)
        {
            var pointer = VrPointerField?.GetValue(inputModule) as VRPointer;
            return pointer == null
                ? null
                :
#if V1_29_1
            pointer.vrController;
#else
                pointer.lastSelectedVrController;
#endif
        }

        internal static void UpdateGrabbedPose(Cam2 camera)
        {
            if (isGrabbingCam && grabbedCamera == camera && controller != null)
            {
                ApplyGrabPose();
            }
        }

        private static void ApplyGrabPose()
        {
            grabbedCamera.WorldToBasePose(
                controller.transform.TransformPoint(grabStartPos),
                GetGrabWorldRotation(),
                out var position,
                out var baseRotation
            );
            var rotation = baseRotation.eulerAngles;

            if (_cameraTransformChangeType != CameraTransformChangeType.MimicController)
            {
                grabbedCamera.Transformer.Position = position;
            }

            // do not update rotation on follower type, will result in weird behavior otherwise
            if (grabbedCamera.Settings.IsFollowerCam())
            {
                return;
            }

            if (_cameraTransformChangeType == CameraTransformChangeType.PushPull && PluginConfig.Instance.EnableSnapping)
            {
                rotation = Snap(rotation);
            }

            grabbedCamera.Transformer.Rotation = Quaternion.Euler(rotation);
        }

        public void Update()
        {
            if (!isGrabbingCam)
            {
                _cameraTransformChangeType = CameraTransformChangeType.PushPull;
                return;
            }

            if (controller != null && grabbedCamera.WorldCam.isActiveAndEnabled)
            {
                var primaryPressed = ControllerUtils.IsPrimaryPressed(controller.node);
                var secondaryPressed = ControllerUtils.IsSecondaryPressed(controller.node);

                if (!_wasPrimaryPressed && primaryPressed)
                {
                    _grabWorldRot = GetGrabWorldRotation();

                    if (_cameraTransformChangeType == CameraTransformChangeType.MimicController)
                    {
                        grabbedCamera.BaseToWorldPose(out var worldPosition, out _);
                        grabStartPos = controller.transform.InverseTransformPoint(worldPosition);
                    }

                    _cameraTransformChangeType = CameraTransformChangeType.ThumbstickRotate;
                    UpdateTooltipText();
                }

                if (!_wasSecondaryPressed && secondaryPressed)
                {
                    grabbedCamera.BaseToWorldPose(out _, out var worldPosition);
                    grabStartRot = Quaternion.Inverse(controller.rotation) * worldPosition;
                    _cameraTransformChangeType = CameraTransformChangeType.MimicController;
                    UpdateTooltipText();
                }

                _wasPrimaryPressed = primaryPressed;
                _wasSecondaryPressed = secondaryPressed;

                // ReSharper disable once RedundantAssignment
                var thumbstick = new Vector2(0f, 0f);
#if V1_29_1
                thumbstick.x = controller.horizontalAxisValue;
                thumbstick.y = controller.verticalAxisValue;
#else
                thumbstick = controller.thumbstick;
#endif
                // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault
                switch (_cameraTransformChangeType)
                {
                    case CameraTransformChangeType.PushPull:
                        var stickDiff = -thumbstick.y * Time.unscaledDeltaTime;
                        grabStartPos -= Vector3.forward * (grabStartPos.magnitude > MinMagnitude
                            ? stickDiff
                            : Mathf.Clamp(stickDiff, float.MinValue, 0));
                        break;
                    case CameraTransformChangeType.ThumbstickRotate:
                        var angle = ThumbstickRotationSpeed * Time.unscaledDeltaTime;
                        _grabWorldRot = Quaternion.AngleAxis(thumbstick.x * angle, Vector3.up)
                                        * _grabWorldRot
                                        * Quaternion.AngleAxis(-thumbstick.y * angle, Vector3.right);
                        break;
                }

                ApplyGrabPose();

                grabbedCamera.TransformChain.Calculate();
                
                UpdateTooltipPose();

                if (controller.triggerValue > 0.5f || (HookFPFCToggle.isInFPFC && Input.GetMouseButton(0)))
                {
                    return;
                }
            }

            FinishCameraMove();
        }

        private static Vector3 Snap(Vector3 vec, float snap = 4f, float step = 45f) => new(
            Snap(vec.x, snap, step),
            Snap(vec.y, snap, step),
            Snap(vec.z, snap, step)
        );

        private static float Snap(float angle, float snap = 4f, float step = 45f)
        {
            var left = angle % step;

            if (left <= snap)
            {
                angle -= left;
            }
            else if (left >= step - snap)
            {
                angle += step - left;
            }

            return angle;
        }

        private static void FinishCameraMove()
        {
            if (!isGrabbingCam)
            {
                return;
            }

            grabbedCamera.Settings.TargetPosition = grabbedCamera.Transformer.Position;
            if (!grabbedCamera.Settings.IsFollowerCam())
            {
                grabbedCamera.Settings.TargetRotation = grabbedCamera.Transformer.Rotation.eulerAngles;
            }

            grabbedCamera.Settings.ApplyPositionAndRotation();

            grabbedCamera.WorldCam.SetPreviewPositionAndSize();

            grabbedCamera.Settings.Save();

            // null check is important! otherwise grabbing a cam without opening cam settings once will result in endless grab loop
            UI.FlowCoordinator.CameraSettingsFlowCoordinator.Instance?.ShowSettingsForCam(grabbedCamera, true);

            grabbedCamera = null;
            isGrabbingCam = false;
            _tooltipText.gameObject.SetActive(false);
        }

        private static Quaternion GetGrabWorldRotation()
        {
            return _cameraTransformChangeType switch
            {
                CameraTransformChangeType.ThumbstickRotate => _grabWorldRot,
                _ => controller.rotation * grabStartRot
            };
        }

        private static void UpdateTooltipPose()
        {
            var camPosition = grabbedCamera.Camera.transform.position;
            var right = Vector3.Cross(Vector3.up, camPosition - controller.position).normalized;
            var position = camPosition + (right * TooltipOffset);
            
            _tooltipText.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - controller.position));
        }

        private static void UpdateTooltipText()
        {
            // ReSharper disable once SwitchStatementHandlesSomeKnownEnumValuesWithDefault
            switch (_cameraTransformChangeType)
            {
                case CameraTransformChangeType.PushPull:
                    _tooltipText.SetText("Push-Pull Mode\nThumbstick: move cam back and forth\n\nTap Primary: Rotation mode\nTap Secondary: Mimic mode");
                    break;
                case CameraTransformChangeType.ThumbstickRotate:
                    _tooltipText.SetText("Rotate Mode\nRotate with thumbstick");
                    break;
                case CameraTransformChangeType.MimicController:
                    _tooltipText.SetText("Mimic mode\nPhysically rotate your controller");
                    break;
            }
        }
    }
}