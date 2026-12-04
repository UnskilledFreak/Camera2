using Camera2.Configuration;
using Camera2.Enums;
using Camera2.HarmonyPatches;
using Camera2.Interfaces;
using Camera2.Managers;
using Camera2.Utils;
using JetBrains.Annotations;
using UnityEngine;
using CameraType = Camera2.Enums.CameraType;

namespace Camera2.Middlewares
{
    internal class ModMapExtensionsMiddleware : CamMiddleware, IMHandler
    {
        [CanBeNull]
        private GameObject _noodleOrigin;
        [CanBeNull]
        private Transform _noodleTrack;

        public bool Pre()
        {
            // We want to parent FP cams as well so that the noodle translations are applied instantly and don't get smoothed out by SmoothFollow
            if (
                !enabled
                || !HookLeveldata.IsModdedMap
                || (!Settings.ModMapExtensions.MoveWithMap && Settings.IsPositionalCam())
            )
            {
                ForceReset();
                return true;
            }

            // fix restart of noodle maps results in black screen
            if (_noodleOrigin is null || _noodleOrigin == null)
            {
                _noodleOrigin = null;
                _noodleTrack = null;
            }

            // Noodle maps do not *necessarily* have a player track if it not actually used            
            if (_noodleOrigin is null)
            {
                var lookupDelay = PluginConfig.Instance.NoodleParentLookupDelay;
                _noodleOrigin = ParentManager.Get("NoodlePlayerTrackHead", lookupDelay) ?? ParentManager.Get("NoodlePlayerTrackRoot", lookupDelay);
            }

            if (_noodleOrigin is not null)
            {
                if (Transformer == null)
                {
                    AddTransformer(TransformerTypeAndOrder.ModMapParenting);
                }

                //if (!ScenesManager.IsOnCustomScene && !HookFPFCToggle.isInFPFC && ScenesManager.LoadedScene != SceneTypes.PlayingModmap)
                if (!HookFPFCToggle.isInFPFC && ScenesManager.LoadedScene != SceneTypes.PlayingModmap)
                {
                    //Cam.LogInfo("modmap WITH movement");
                    ScenesManager.SwitchToScene(SceneTypes.PlayingModmap);
                }

                if (_noodleTrack is null)
                {
                    ResolveTrack();
                }

                GetTrackPose(_noodleTrack, out var position, out var rotation);
                
                Transformer!.Rotation = rotation;
                Transformer!.Position = Settings.IsFollowerCam()
                    ? Cam.CalculatePositionOffsetOnRotation(rotation, position)
                    : position;
                
                return true;
            }

            if (_noodleOrigin is null)
            {
                /*
                if (!ScenesManager.IsOnCustomScene && !HookFPFCToggle.isInFPFC && ScenesManager.LoadedScene != SceneTypes.PlayingModmapNoMotion)
                {
                    Cam.LogInfo("modmap without movement");
                    //ScenesManager.SwitchToScene(SceneTypes.PlayingModmapNoMotion);
                }
                //*/
                return true;
            }

            Transformer.Position = Vector3.zero;
            Transformer.Rotation = Quaternion.identity;

            _noodleOrigin = null;
            _noodleTrack = null;

            return true;
        }

        public void Post() { }

        public void CamConfigReloaded() { }

        public void ForceReset()
        {
            RemoveTransformer(TransformerTypeAndOrder.ModMapParenting);
            _noodleOrigin = null;
            _noodleTrack = null;
        }

        internal bool TryGetFollowerParentPose(out Vector3 position, out Quaternion rotation)
        {
            if (Transformer == null || _noodleOrigin == null)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                return false;
            }

            GetTrackPose(_noodleTrack, out position, out rotation);
            
            position += HookRoomAdjust.Position - (rotation * HookRoomAdjust.Position);

            return true;
        }

        private void ResolveTrack()
        {
            var marker = _noodleOrigin!.transform;
            _noodleTrack = marker.parent != null && marker.GetComponent("MirrorParentTransform") != null 
                ? marker.parent 
                : marker;
        }

        private static void GetTrackPose(Transform track, out Vector3 position, out Quaternion rotation)
        {
            position = track.localPosition;
            rotation = track.localRotation;

            for (var parent = track.parent; parent != null && parent.name == "ParentObject"; parent = parent.parent)
            {
                position = parent.localPosition + (parent.localRotation * Vector3.Scale(parent.localScale, position));
                rotation = parent.localRotation * rotation;
            }
        }
    }
}