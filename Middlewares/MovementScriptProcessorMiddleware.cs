using System.Linq;
using Camera2.Interfaces;
using Camera2.Managers;
using Camera2.Utils;
using Camera2.Enums;
using Camera2.Extensions;
using Camera2.MovementScript;
using UnityEngine;
using CameraType = Camera2.Enums.CameraType;

namespace Camera2.Middlewares
{
    internal class MovementScriptProcessorMiddleware : CamMiddleware, IMHandler
    {
        private Script _loadedScript;
        private Script _sourceScript;
        private float _currentAnimationTime;
        private int _frameIndex;
        private float _lastFov;
        private Vector3 _lastPos = Vector3.zero;
        private Quaternion _lastRot = Quaternion.identity;
        private float _lastAnimTime;
        private bool _wasInAndIsFinished;
        private bool _isPaused;
        private ScriptFrame _blendFrame;
        private int _loopIndex;
        private float _fakeZoomFov;

        private ScriptFrame TargetScriptFrame => _loadedScript.Frames[_frameIndex];

        internal bool FollowerControlsRotation { get; private set; }
        
        internal bool FollowerUsesFakeZoom { get; private set; }

        private void Reset()
        {
            FollowerControlsRotation = false;
            FollowerUsesFakeZoom = false;
            _blendFrame = null;

            if (_wasInAndIsFinished)
            {
                return;
            }

            _isPaused = false;

            if (Transformer != null)
            {
                Transformer.Position = Vector3.zero;
                Transformer.Rotation = Quaternion.identity;

                if (Chain.HasType(TransformerTypeAndOrder.MovementScriptProcessor))
                {
                    RemoveTransformer(TransformerTypeAndOrder.MovementScriptProcessor);
                }

                /*
                if (Settings.MovementScript.FromOrigin)
                {
                    Cam.Settings.ApplyPositionAndRotation();
                }
                */
            }

            _currentAnimationTime = 0f;
            _lastAnimTime = 0;

            if (_loadedScript == null)
            {
                return;
            }

            _loadedScript = null;
            _sourceScript = null;
            _frameIndex = 0;
            _lastFov = 0f;
            _fakeZoomFov = 0f;
            Cam.Camera.fieldOfView = Settings.FOV;
        }

        public void Post() { }

        public void CamConfigReloaded() => Reset();

        public void OnDisable() => Reset();

        public bool Pre()
        {
            if (
                _wasInAndIsFinished
                || Cam.Settings.Type == CameraType.FirstPerson
                || Cam.Settings.Type == CameraType.Attached
                || Settings.MovementScript.ScriptList.Length == 0
                || (!SceneUtil.IsInSong && !Settings.MovementScript.EnableInMenu)
            )
            {
                Reset();
                return true;
            }

            if (_isPaused && _loadedScript != null)
            {
                return true;
            }

            if (_loadedScript == null)
            {
                _sourceScript = MovementScriptManager.GetRandomFromPossibles(Settings.MovementScript.ScriptList);
                _loadedScript = _sourceScript;
                
                if (_sourceScript == null)
                {
                    return true;
                }

                //_lastFov = Cam.Camera.fieldOfView;
                _lastFov = Settings.FOV;
                if (!IsFakeZoomAllowed(_sourceScript.Frames.FirstOrDefault()))
                {
                    Cam.Camera.fieldOfView = Settings.FOV;
                }

                if (_sourceScript.Frames.Any(x => x.RandomPosition.Enabled))
                {
                    var copy = new Script
                    {
                        Name = _sourceScript.Name, 
                        Loop = _sourceScript.Loop, 
                        SyncToSong = _sourceScript.SyncToSong,
                    };
                    copy.Frames.AddRange(_sourceScript.Frames.Select(x => x.Clone()));
                    copy.PopulateTimes();
                    _loadedScript = copy;
                }

                _loopIndex = 0;
                
                RandomizeFrames();

                Cam.LogInfo($"Applying Movement script {_loadedScript.Name} for camera {Cam.Name}");

                AddTransformer(TransformerTypeAndOrder.MovementScriptProcessor);
                FollowerControlsRotation = Settings.IsFollowerCam();
            }

            if (!_loadedScript.IsPlayable)
            {
                Reset();
                return true;
            }

            if (_frameIndex >= _loadedScript.Frames.Count)
            {
                _frameIndex = 0;
            }

            if (_loadedScript.SyncToSong && SceneUtil.IsInSong)
            {
                /*
                 * In MP the TimeSyncController doesn't exist in the countdown phase,
                 * so if the script is synced to the song we'll just hard lock the time
                 * at 0 if the controller doesn't exist
                 */
                _currentAnimationTime = !SceneUtil.HasSongPlayer ? 0 : SceneUtil.AudioTimeSyncController.songTime;
            }
            else
            {
                _currentAnimationTime += Cam.TimeSinceLastRender;
            }

            if (Settings.MovementScript.FromOrigin)
            {
                Cam.Transformer.Position = Vector3.zero;
                Cam.Transformer.Rotation = Quaternion.identity;
            }

            if (_currentAnimationTime > _loadedScript.ScriptDuration)
            {
                if (!_loadedScript.Loop)
                {
                    if (!Settings.IsFollowerCam())
                    {
                        return true;
                    }

                    RemoveTransformer(TransformerTypeAndOrder.MovementScriptProcessor);
                    Settings.UnOverriden(delegate
                    {
                        Settings.TargetPosition = _loadedScript.Frames.Last().Position;
                    });
                    Settings.ApplyPositionAndRotation();
                    _wasInAndIsFinished = true;
                    return true;
                }

                var loopIndex = _loadedScript.SyncToSong && SceneUtil.IsInSong
                    ? Mathf.FloorToInt(_currentAnimationTime / _loadedScript.ScriptDuration)
                    : _loopIndex + 1;

                if (loopIndex != _loopIndex)
                {
                    _loopIndex = loopIndex;
                    RandomizeFrames();
                }
                
                _currentAnimationTime %= _loadedScript.ScriptDuration;
                _lastAnimTime = _currentAnimationTime;
                _frameIndex = 0;
            }

            Transformer.ApplyAsAbsolute = Settings.IsFollowerCam();

            var fovBeforeSteps = Cam.Camera.fieldOfView;
            ScriptFrame currentStep = null;
            
            if (FollowerUsesFakeZoom)
            {
                _lastFov = _fakeZoomFov = fovBeforeSteps;
            }

            for (;;)
            {
                // Rollback logic for skipping through replays
                if (_lastAnimTime > _currentAnimationTime)
                {
                    while (_frameIndex > 0)
                    {
                        _frameIndex--;

                        if (TargetScriptFrame.StartTime <= _currentAnimationTime)
                        {
                            break;
                        }
                    }

                    _lastAnimTime = _currentAnimationTime;
                }

                if (TargetScriptFrame.StartTime > _currentAnimationTime)
                {
                    break;
                }

                if (TargetScriptFrame.TransitionEndTime <= _currentAnimationTime)
                {
                    _lastPos = Transformer.Position = TargetScriptFrame.Position;
                    ApplyRotation(TargetScriptFrame, 1f, true);
                    FollowerUsesFakeZoom = IsFakeZoomAllowed(TargetScriptFrame);
                    currentStep = TargetScriptFrame;
                    if (TargetScriptFrame.FOV > 0)
                    {
                        _lastFov = Cam.Camera.fieldOfView = TargetScriptFrame.FOV;
                    } 
                    else if (FollowerUsesFakeZoom && _fakeZoomFov > 0f)
                    {
                        _lastFov = _fakeZoomFov;
                    }
                }
                else if (TargetScriptFrame.StartTime <= _currentAnimationTime)
                {
                    var frameProgress = (_currentAnimationTime - TargetScriptFrame.StartTime) / TargetScriptFrame.Duration;

                    if (TargetScriptFrame.Transition == MoveType.Eased)
                    {
                        frameProgress = Easings.EaseInOutCubic01(frameProgress);
                    }

                    Transformer.Position = Vector3.LerpUnclamped(_lastPos, TargetScriptFrame.Position, frameProgress);
                    ApplyRotation(TargetScriptFrame, frameProgress, false);
                    FollowerUsesFakeZoom = IsFakeZoomAllowed(TargetScriptFrame);
                    currentStep = TargetScriptFrame;
                    
                    if (TargetScriptFrame.FOV > 0f)
                    {
                        Cam.Camera.fieldOfView = Mathf.LerpUnclamped(_lastFov, TargetScriptFrame.FOV, frameProgress);
                    }

                    break;
                }

                if (++_frameIndex < _loadedScript.Frames.Count)
                {
                    continue;
                }

                _frameIndex = 0;
                break;
            }

            if (FollowerUsesFakeZoom)
            {
                Cam.Camera.fieldOfView = fovBeforeSteps;
            }
            else if (currentStep is { FOV: <= 0f} && HasFakeZoom())
            {
                Cam.Camera.fieldOfView = _lastFov;
            }
            
            _lastAnimTime = _currentAnimationTime;

            return true;
        }

        private void ApplyRotation(ScriptFrame frame, float frameProgress, bool isReached)
        {
            var followerControlsRotation = Settings.IsFollowerCam() && frame.OnFollowerIgnoreRotation;

            if (followerControlsRotation != FollowerControlsRotation)
            {
                FollowerControlsRotation = followerControlsRotation;
                _blendFrame = frame.OnFollowerSmoothRotation && !isReached ? frame : null;

                if (!followerControlsRotation)
                {
                    if (_blendFrame != null)
                    {
                        _lastRot = Chain.Rotation;
                    }

                    Chain.Remove(TransformerTypeAndOrder.Follower);
                }
            }

            if (!followerControlsRotation)
            {
                if (isReached)
                {
                    _lastRot = Transformer.Rotation = frame.Rotation;
                }
                else
                {
                    Transformer.Rotation = Quaternion.LerpUnclamped(_lastRot, frame.Rotation, frameProgress);
                }
            }
            else if (!Chain.HasType(TransformerTypeAndOrder.Follower))
            {
                Transformer.Rotation = _lastRot;
            }
            else if (isReached || _blendFrame != frame)
            {
                Transformer.Rotation = Quaternion.identity;
            }
            else
            {
                var followerRotation = GetTransformer(TransformerTypeAndOrder.Follower).Rotation;
                Transformer.Rotation = Quaternion.LerpUnclamped(_lastRot, followerRotation, frameProgress) * Quaternion.Inverse(followerRotation);
            }

            if (isReached)
            {
                _blendFrame = null;
            }
        }

        public void ForceReset()
        {
            _wasInAndIsFinished = false;
        }

        internal void StopScript()
        {
            _wasInAndIsFinished = false;
            Reset();
        }

        internal void SetPaused(bool isPaused)
        {
            _isPaused = isPaused;
        }

        private void RandomizeFrames()
        {
            if (_loadedScript == _sourceScript)
            {
                return;
            }

            Cam.LogDebug("Randomizing frames");

            for (var i = 0; i < _sourceScript.Frames.Count; i++)
            {
                var frame = _sourceScript.Frames[i];
                if (!frame.RandomPosition.Enabled)
                {
                    continue;
                }

                var delta = frame.RandomPosition.Boundary.FromAbsoluteToMiddlePoint();
                var offset = new Vector3(
                    Random.Range(-delta.x, delta.x),
                    Random.Range(-delta.y, delta.y),
                    Random.Range(-delta.z, delta.z)
                );
                _loadedScript.Frames[i].Position = frame.Position + (frame.RandomPosition.FollowRotation ? frame.Rotation * offset : offset);
            }
        }
        
        private bool HasFakeZoom() => Settings.IsFollowerCam() && Settings.SmoothFollow.FollowerFakeZoom.IsValid();

        private bool IsFakeZoomAllowed(ScriptFrame frame)
        {
            return frame is
                   {
                       OnFollowerEnableFakeZoom: true, 
                       FOV: <= 0f
                   }
                   && HasFakeZoom();
        }
    }
}