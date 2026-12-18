using System.Collections.Generic;
using Camera2.Enums;
using Camera2.Extensions;
using Camera2.Interfaces;
using Camera2.Utils;
using UnityEngine;
using CameraType = Camera2.Enums.CameraType;
using Random = System.Random;

namespace Camera2.Middlewares
{
    internal class FollowerMiddleware : CamMiddleware, IMHandler
    {
        private static readonly Random SeedSource = new();

        private Random _random = new(SeedSource.Next());
        private bool _isInMovementScript;
        private MovementScriptProcessorMiddleware _scriptProcessor;
        private readonly Dictionary<int, int> _inDrunkCooldown = new();
        private Vector3 _drunkPosition = Vector3.zero;
        private Vector3 _drunkRotation = Vector3.zero;
        private Vector3 _drunkPositionOffset = Vector3.zero;

        public void OnEnable()
        {
            TeleportOnNextFrame = true;
            _random = new Random(SeedSource.Next());
        }

        public bool Pre()
        {
            if (!Settings.IsFollowerCam())
            {
                RemoveTransformer(TransformerTypeAndOrder.Follower);
                return true;
            }

            if (Settings.Parent == null)
            {
                // do render like a positionable would if no target is set
                return true;
            }

            var isInMovementScript = Chain.HasType(TransformerTypeAndOrder.MovementScriptProcessor);
            var useFakeZoom = Settings.SmoothFollow.FollowerFakeZoom.IsValid() && (!isInMovementScript || ScriptAllowsFakeZoom());

            // don't track until MovementScript is done
            if (isInMovementScript && !ScriptLeavesRotationToFollower())
            {
                // remove follower chain so rotations won't stick
                RemoveTransformer(TransformerTypeAndOrder.Follower);
                _isInMovementScript = true;

                if (useFakeZoom)
                {
                    var targetDirection = GetTargetDirection();
                    ApplyFakeZoom(targetDirection, targetDirection + _drunkPositionOffset + GetLookAtPositionOffset());
                }

                return true;
            }

            if (Transformer == null)
            {
                TeleportOnNextFrame = true;

                AddTransformer(TransformerTypeAndOrder.Follower);
                Settings.ApplyPositionAndRotation();
            }

            // position to look at, not the cams position
            var realTargetPosition = GetTargetDirection();

            GetRandomIf(1, 80, 20, 20, 20, -10, 10, ref _drunkPositionOffset);

            var targetPositionWithOffset = realTargetPosition + _drunkPositionOffset + GetLookAtPositionOffset();
            
            if (useFakeZoom)
            {
                ApplyFakeZoom(realTargetPosition, targetPositionWithOffset);
            }

            // calculate the vector where "up" is, this is only used for noodle maps with player movement
            var upVector = Vector3.up;
            if (Chain.HasType(TransformerTypeAndOrder.ModMapParenting))
            {
                var transformer = GetTransformer(TransformerTypeAndOrder.ModMapParenting);
                if (transformer.Rotation.eulerAngles.z != 0)
                {
                    upVector = (Cam.Transformer.Position - GetTransformer(TransformerTypeAndOrder.ModMapParenting).Position).normalized;
                }
            }

            var lookRotation = Quaternion.LookRotation(targetPositionWithOffset, upVector);

            // calculate the rotation offset
            if (!Settings.SmoothFollow.FollowerUseOffsetRotationAsPosition && !Settings.SmoothFollow.FollowerOffsetPositionIsRelative)
            {
                var rotOffset = Quaternion.Euler(Settings.TargetRotation);
                if (Settings.SmoothFollow.FollowerUseOrganic)
                {
                    rotOffset = Quaternion.Inverse(rotOffset);
                }

                lookRotation *= rotOffset;
            }

            if (_isInMovementScript)
            {
                _isInMovementScript = false;
            }

            if (TeleportOnNextFrame)
            {
                TeleportOnNextFrame = false;
                Transformer!.Rotation = lookRotation;
            }
            else
            {
                GetRandomIf(2, 70, 30, 30, 45, -30, 30, ref _drunkRotation);
                Transformer!.Rotation = Transformer.Rotation.Slerp(lookRotation * Quaternion.Euler(_drunkRotation), GetSlerpTime(Settings.SmoothFollow.Rotation, GetRandomNumber(5f, 50f)));
            }

            GetRandomIf(3, 50, 20, 5, 10, -1.5f, 1.5f, ref _drunkPosition, true);
            if (Settings.Type == CameraType.FollowerDrunk)
            {
                if (_drunkPosition != Vector3.zero)
                {
                    Transformer.Position = Transformer.Position.Slerp(_drunkPosition, GetSlerpTime(Settings.SmoothFollow.Position, GetRandomNumber(50f, 150f)));
                }
            }
            else
            {
                Transformer.Position = Vector3.zero;
            }

            return true;
        }

        public void Post() { }

        public void CamConfigReloaded()
        {
            Settings.ParentReset();
        }

        public void ForceReset()
        {
            _inDrunkCooldown.Clear();
            _drunkPosition = Vector3.zero;
            _drunkPositionOffset = Vector3.zero;
            _drunkRotation = Vector3.zero;
        }

        private bool ScriptLeavesRotationToFollower()
        {
            if (_scriptProcessor == null)
            {
                _scriptProcessor = GetComponent<MovementScriptProcessorMiddleware>();
            }

            return _scriptProcessor != null && _scriptProcessor.FollowerControlsRotation;
        }

        private float GetSlerpTime(float multiplier, float drunk = 1f) => Cam.TimeSinceLastRender * (Settings.Type == CameraType.FollowerDrunk ? multiplier / drunk : multiplier);

        private void GetRandomIf(int type, int percentage, int x, int y, int z, float min, float max, ref Vector3 writeTo, bool relativeToPosition = false)
        {
            if (!_inDrunkCooldown.ContainsKey(type))
            {
                _inDrunkCooldown.Add(type, 0);
            }

            if (Settings.Type != CameraType.FollowerDrunk || !IsRandomHeck(percentage))
            {
                return;
            }

            if (_inDrunkCooldown[type] == 0)
            {
                _inDrunkCooldown[type] = 1500;
                writeTo = GetRandomVector(x, y, z, min, max);
                if (relativeToPosition)
                {
                    writeTo += Transformer.Position;
                }
            }

            _inDrunkCooldown[type]--;
        }

        private bool IsRandomHeck(int percentage) => _random.Next(0, 100) < percentage;

        private Vector3 GetRandomVector(int p1, int p2, int p3, float min, float max)
        {
            return new Vector3(
                IsRandomHeck(p1) ? GetRandomNumber(min, max) : 0,
                IsRandomHeck(p2) ? GetRandomNumber(min, max) : 0,
                IsRandomHeck(p3) ? GetRandomNumber(min, max) : 0
            );
        }

        private float GetRandomNumber(float minimum, float maximum)
        {
            return (float)((_random.NextDouble() * (maximum - minimum)) + minimum);
        }

        private Vector3 GetTargetDirection() => Settings.Parent.position - Cam.Camera.transform.localPosition;

        private Vector3 GetLookAtPositionOffset()
        {
            if (!Settings.SmoothFollow.FollowerUseOffsetRotationAsPosition)
            {
                return Vector3.zero;
            }

            return Settings.SmoothFollow.FollowerOffsetPositionIsRelative
                ? Vector3.Scale(Settings.SmoothFollow.FollowerOffsetPositionRelativeType switch
                {
                    FollowerPositionOffsetType.Right => Settings.Parent.right,
                    FollowerPositionOffsetType.Left => -Settings.Parent.right,
                    FollowerPositionOffsetType.Up => Settings.Parent.up,
                    FollowerPositionOffsetType.Down => -Settings.Parent.up,
                    FollowerPositionOffsetType.Forward => Settings.Parent.forward,
                    FollowerPositionOffsetType.Backward => -Settings.Parent.forward,
                    _ => Settings.Parent.forward
                }, Settings.TargetRotation)
                : Settings.TargetRotation;
        }

        private void ApplyFakeZoom(Vector3 targetDirection, Vector3 targetDirectionWithOffset)
        {
            var fakeZoom = Settings.SmoothFollow.FollowerFakeZoom;
            var distance = (fakeZoom.IgnorePositionOffset ? targetDirection : targetDirectionWithOffset).magnitude;
            var fovDelta = fakeZoom.FarthestFOV - fakeZoom.NearestFOV;
            
            Cam.Camera.fieldOfView = (Mathf.Clamp(distance / fakeZoom.Distance, .01f, 1f) * fovDelta) + fakeZoom.NearestFOV;
        }

        private bool ScriptAllowsFakeZoom()
        {
            if (_scriptProcessor == null)
            {
                _scriptProcessor = GetComponent<MovementScriptProcessorMiddleware>();
            }

            return _scriptProcessor != null && _scriptProcessor.FollowerUsesFakeZoom;
        }
    }
}