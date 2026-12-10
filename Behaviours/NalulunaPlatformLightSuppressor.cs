using System;
using System.Windows.Forms.VisualStyles;
using Camera2.HarmonyPatches;
using Camera2.Utils;
using UnityEngine;

namespace Camera2.Behaviours;

internal class NalulunaPlatformLightSuppressor : MonoBehaviour
{
    private Cam2 _cam;
    private Light _suppressedLight;

    public void Init(Cam2 cam)
    {
        _cam = cam;
    }

    public void OnPreCull()
    {
        if (!_cam.Settings.IgnoreNalulunaAvatarsPlatformLights || !HookLeveldata.IsVivifyMap || !NalulunaAvatarsUtil.IsInstalled)
        {
            return;
        }
        
        var platformLight = NalulunaAvatarsUtil.GetPlatformLight();
        if (platformLight == null || !platformLight.enabled)
        {
            return;
        }
        
        platformLight.enabled = false;
        _suppressedLight = platformLight;
    }

    public void OnPostRender()
    {
        Restore();
    }

    public void OnDisable()
    {
        Restore();
    }

    private void Restore()
    {
        if (_suppressedLight != null)
        {
            _suppressedLight.enabled = true;
        }
        
        _suppressedLight = null;
    }
}