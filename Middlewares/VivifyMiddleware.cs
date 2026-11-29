using Camera2.Interfaces;
using UnityEngine;

namespace Camera2.Middlewares;

internal class VivifyMiddleware : CamMiddleware, IMHandler
{
    private Behaviour _postProcessingBehaviour;
    private Behaviour _cameraPropertyBehaviour;
    private bool _resolved;
    private bool _wasIgnoring;
    
    public bool Pre()
    {
        if (!_resolved)
        {
            Resolve();
        }

        if (_postProcessingBehaviour != null)
        {
            if (Settings.IgnoreVivifyEffects)
            {
                if (_postProcessingBehaviour.enabled)
                {
                    _postProcessingBehaviour.enabled = false;
                }
            }
            else if (_wasIgnoring)
            {
                _postProcessingBehaviour.enabled = true;
            }
        }

        if (_cameraPropertyBehaviour != null && _cameraPropertyBehaviour.enabled == Settings.IgnoreVivifyEffects)
        {
            _cameraPropertyBehaviour.enabled = !Settings.IgnoreVivifyEffects;
        }

        _wasIgnoring = Settings.IgnoreVivifyEffects;
        
        return true;
    }

    public void Post() { }

    public void CamConfigReloaded() { }

    public void ForceReset()
    {
        _resolved = false;
    }

    private void Resolve()
    {
        foreach (var behaviour in Cam.Camera.GetComponents<Behaviour>())
        {
            switch (behaviour.GetType().FullName)
            {
                case "Vivify.PostProcessing.PostProcessingController":
                    _postProcessingBehaviour = behaviour;
                    break;
                case "Vivify.Controllers.CameraPropertyController":
                    _cameraPropertyBehaviour = behaviour;
                    break;
            }
        }
        
        _resolved = true;
    }
}