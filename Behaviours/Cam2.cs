using Camera2.Configuration;
using Camera2.HarmonyPatches;
using Camera2.Interfaces;
using Camera2.Middlewares;
using Camera2.UI;
using Camera2.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Camera2.Behaviours.Spout;
using Camera2.Enums;
using Camera2.Handler;
using Camera2.Managers;
using Camera2.UI.ViewController;
using JetBrains.Annotations;
using UnityEngine;
using CameraType = Camera2.Enums.CameraType;

namespace Camera2.Behaviours
{
    internal class Cam2 : MonoBehaviour
    {
        private static ConfigHandler _config => ConfigHandler.Instance;

        private static readonly HashSet<string> CameraBehavioursToDestroy = new HashSet<string>
        {
            "AudioListener",
            "LIV",
            "MainCamera",
            "MeshCollider",
#if !V1_29_1
            "TrackedPoseDriver",
            "DepthTextureController"
#endif
        };

        internal string Name { get; private set; }
        internal Camera Camera { get; private set; }
        internal CameraSettings Settings { get; private set; }
        internal RenderTexture RenderTexture { get; private set; }
        internal CameraDesktopView PreviewImage { get; private set; }
        internal PositionableCam WorldCam { get; private set; }
        internal IMHandler[] Middlewares { get; private set; }
        internal float TimeSinceLastRender { get; private set; }
        internal bool Destroying { get; private set; }
        internal bool IsTemporary { get; set; }

        internal Transformer Transformer;
        internal TransformChain TransformChain;
        private ParentShield _shield;
        public SpoutHandler SpoutHandler { get; private set; }

        internal string ConfigPath => _config.GetCameraPath(Name);

        internal bool IsCurrentlySelectedInSettings => UI.FlowCoordinator.CameraSettingsFlowCoordinator.Instance != null && UI.FlowCoordinator.CameraSettingsFlowCoordinator.Instance.CameraListViewController.isActiveAndEnabled && CameraSettingsViewController.CurrentCam == this;

        // Naluluna also uses reflection onto Kinsi's spaghetti... great...
        [UsedImplicitly]
        internal Camera UCamera => Camera;

        public void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        public void LogInfo(string message) => Plugin.Log.Info($"Cam '{Name}': {message}");
        public void LogDebug(string message) => Plugin.Log.Debug($"Cam '{Name}': {message}");
        public void LogError(string message) => Plugin.Log.Error($"Cam '{Name}': {message}");

        public void LogError(Exception exception)
        {
            Plugin.Log.Error($"Cam '{Name}': Exception!");
            Plugin.Log.Error(exception);
        }

        public bool Rename(string newName)
        {
            newName = string.Concat(newName.Split(Path.GetInvalidFileNameChars())).Trim();
            if (newName.Length == 0)
            {
                return false;
            }

            if (newName == Name)
            {
                return false;
            }

            foreach (var scene in ScenesManager.Settings.Scenes.Values.Concat(ScenesManager.Settings.CustomScenes.Values).Where(scene => scene.Contains(Name)))
            {
                scene.Remove(Name);
                scene.Add(newName);
            }

            Settings.Save();
            File.Move(ConfigPath, _config.GetCameraPath(newName));
            Init(newName, rename: true);
            ScenesManager.Settings.Save();

            return true;
        }

        internal void ForceResetMiddleWares()
        {
            foreach (var middleware in Middlewares)
            {
                middleware.ForceReset();
            }
        }

        public void SetOrigin(Transform parent, bool startFromParentTransform = true, bool unparentOnDisable = true)
        {
            if (transform.parent == parent)
            {
                return;
            }

            if (parent == null)
            {
                transform.parent = null;

                DontDestroyOnLoad(gameObject);
            }
            else
            {
                if (_shield == null)
                {
                    _shield = new GameObject($"Cam2_{Name}_Parenter").AddComponent<ParentShield>();
                }

                _shield.Init(this, parent, !startFromParentTransform);

                transform.SetParent(_shield.transform, !startFromParentTransform);
            }

            Settings.ApplyPositionAndRotation();
        }

        internal void UpdateRenderTextureAndView()
        {
            if (Settings.Spout.Enabled && RenderTexture != null)
            {
                return;
            }
            
            var width = (int)Math.Round(Settings.ViewRect.Width * Screen.width * Settings.RenderScale);
            var height = (int)Math.Round(Settings.ViewRect.Height * Screen.height * Settings.RenderScale);

            var sizeChanged = RenderTexture == null || RenderTexture.width != width || RenderTexture.height != height || RenderTexture.antiAliasing != Settings.AntiAliasing;

            if (sizeChanged)
            {
                if (RenderTexture != null)
                {
                    RenderTexture.Release();
                }

                RenderTexture = new RenderTexture(width, height, 24)
                {
                    //, RenderTextureFormat.ARGB32
                    useMipMap = false, 
                    antiAliasing = Settings.AntiAliasing, 
                    anisoLevel = 1, 
                    useDynamicScale = false
                };

                Camera.aspect = (float)width / height;
                Camera.targetTexture = RenderTexture;

                if (WorldCam != null)
                {
                    WorldCam.SetSource(this);
                }

                PrepareMiddleWareRender(true);
            }

            if (PreviewImage != null && (sizeChanged || PreviewImage.Rect.anchorMin != Settings.ViewRect.MinAnchor()))
            {
                PreviewImage.SetSource(this);
            }
        }

        internal void ShowWorldCamIfNecessary()
        {
            if (WorldCam == null)
            {
                return;
            }

            var doShowCam = Settings.IsPositionalCam()
                            && Settings.WorldCamVisibility != WorldCamVisibility.Hidden
                            && (
                                Settings.WorldCamVisibility != WorldCamVisibility.HiddenWhilePlaying
                                || !SceneUtil.IsSongPlaying
                            );

            WorldCam.gameObject.SetActive(doShowCam || (CameraSettingsViewController.CurrentCam == this && Settings.Type != CameraType.FirstPerson));
        }

        internal void UpdateDepthTextureActive()
        {
            if (Camera != null)
            {
#if PRE_1_40_8
                Camera.depthTextureMode = InitOnMainAvailable.UseDepthTexture || Settings?.PostProcessing.ForceDepthTexture == true ? DepthTextureMode.Depth : DepthTextureMode.None;
#else
                Camera.depthTextureMode = HookSettingsManager.UseDepthTexture || Settings?.PostProcessing.ForceDepthTexture == true ? DepthTextureMode.Depth : DepthTextureMode.None;
#endif
            }
        }

        public void Init(string camName, CameraDesktopView cameraDesktopView = null, bool loadConfig = false, bool rename = false)
        {
            if (Name != null)
            {
                if (!rename)
                {
                    return;
                }

                Name = camName;
                if (loadConfig)
                {
                    Settings.Load();
                }

                return;
            }

            Name = camName;
            PreviewImage = cameraDesktopView;

            var camClone = Instantiate(SceneUtil.GetMainCameraButReally(), Vector3.zero, Quaternion.identity, transform);
            camClone.name = "Cam";

            Camera = camClone.GetComponent<Camera>();
            Camera.farClipPlane = 5000f;
            Camera.enabled = false;
            Camera.tag = "Untagged";
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.stereoTargetEye = StereoTargetEyeMask.None;

            UpdateDepthTextureActive();

            TransformChain = new TransformChain(this);
            Transformer = TransformChain.AddOrGet(TransformerTypeAndOrder.PositionOffset, false);

            foreach (Transform child in camClone.transform)
            {
                Destroy(child.gameObject);
            }

            foreach (var component in camClone.GetComponents<Behaviour>())
            {
                if (CameraBehavioursToDestroy.Contains(component.GetType().Name))
                {
                    DestroyImmediate(component);
                }
            }

            WorldCam = new GameObject("WorldCam").AddComponent<PositionableCam>();
            WorldCam.transform.parent = camClone.transform;

            Settings = new CameraSettings(this);
            Settings.Load(loadConfig);

            Middlewares =
            [
                MakeMiddleware<MultiplayerMiddleware>(),
                MakeMiddleware<FpsLimiterMiddleware>(),
                MakeMiddleware<SmoothFollowMiddleware>(),
                MakeMiddleware<ModMapExtensionsMiddleware>(),
                MakeMiddleware<Follow360Middleware>(),
                MakeMiddleware<FollowerMiddleware>(),
                MakeMiddleware<MovementScriptProcessorMiddleware>(),
                MakeMiddleware<VivifyMiddleware>(),
                MakeMiddleware<VmcAvatarMiddleware>()
            ];
            camClone.AddComponent<CamPostProcessor>().Init(this);
            camClone.AddComponent<NalulunaPlatformLightSuppressor>().Init(this);

            SpoutHandler = camClone.AddComponent<SpoutHandler>();
            SpoutHandler.Init(this);

            LogInfo("loaded");
        }

        public Vector3 CalculatePositionOffsetOnRotation(Quaternion quaternion, Vector3 offset)
        {
            return (quaternion * (Transformer.Position - HookRoomAdjust.Position)) + HookRoomAdjust.Position - Transformer.Position + offset;
        }

        internal void BaseToWorldPose(out Vector3 position, out Quaternion rotation)
        {
            GetParentPose(out var parentPosition, out var parentRotation, out var isAbsolute);

            if (isAbsolute)
            {
                position = parentPosition + Transformer.Position;
                rotation = Transformer.Rotation * parentRotation;
            }
            else
            {
                position = parentPosition + (parentRotation * Transformer.Position);
                rotation = parentRotation * Transformer.Rotation;
            }
        }

        internal void WorldToBasePose(Vector3 worldPosition, Quaternion worldRotation, out Vector3 position, out Quaternion rotation)
        {
            GetParentPose(out var parentPosition, out var parentRotation, out var isAbsolute);
            var toParentSpace = Quaternion.Inverse(parentRotation);

            if (isAbsolute)
            {
                position = worldPosition - parentPosition;
                rotation = worldRotation * toParentSpace;
            }
            else
            {
                position = toParentSpace * (worldPosition - parentPosition);
                rotation = toParentSpace * worldRotation;
            }
        }

        private void GetParentPose(out Vector3 position, out Quaternion rotation, out bool isAbsolute)
        {
            if (Settings.IsFollowerCam())
            {
                foreach (var middleware in Middlewares)
                {
                    if (middleware is ModMapExtensionsMiddleware modMapExtensions && modMapExtensions.TryGetFollowerParentPose(out position, out rotation))
                    {
                        isAbsolute = false;
                        return;
                    }
                }
            }

            TransformChain.CalculateBefore(TransformerTypeAndOrder.PositionOffset, out position, out rotation);
            isAbsolute = Transformer.ApplyAsAbsolute;
        }

        private IMHandler MakeMiddleware<T>() where T : CamMiddleware, IMHandler
        {
            return gameObject.AddComponent<T>().Init(this);
        }

        private void LateUpdate()
        {
            TimeSinceLastRender += Time.deltaTime;

            if (Camera != null && RenderTexture != null)
            {
                PrepareMiddleWareRender();
            }
        }

        internal void PrepareMiddleWareRender(bool forceRender = false)
        {
            if (Camera == null || RenderTexture == null || Middlewares == null)
            {
                return;
            }

            foreach (var middleware in Middlewares)
            {
                if (!middleware.Pre() && !forceRender)
                {
                    return;
                }
            }

            CamPositioner.UpdateGrabbedPose(this);
            TransformChain.Calculate();
            Camera.enabled = true;

            if (forceRender)
            {
                Camera.Render();
            }
        }

        internal void PostprocessCompleted()
        {
            Camera.enabled = false;

            foreach (var t in Middlewares)
            {
                t.Post();
            }

            TimeSinceLastRender = 0f;
#if FPSCOUNT
			renderedFrames++;
#endif
        }

        private void OnEnable()
        {
            // Force a render here, so we don't end up with a stale image after having just enabled this camera
            PrepareMiddleWareRender(true);
            if (PreviewImage != null)
            {
                PreviewImage.gameObject.SetActive(true);
            }

            ShowWorldCamIfNecessary();
        }

        private void OnDisable()
        {
            if (PreviewImage != null)
            {
                PreviewImage.gameObject.SetActive(false);
            }

            ShowWorldCamIfNecessary();
        }

        private void OnDestroy()
        {
            Destroying = true;
            gameObject.SetActive(false);

            if (PreviewImage != null)
            {
                Destroy(PreviewImage.gameObject);
            }

            if (_shield != null)
            {
                Destroy(_shield.gameObject);
            }

            if (RenderTexture != null)
            {
                if (Camera != null)
                {
                    Camera.targetTexture = null;
                }

                RenderTexture.Release();
                Destroy(RenderTexture);
            }

            Destroy(gameObject);
        }

        private void Update() => SpoutHandler.UpdateIfDirty();
    }
}