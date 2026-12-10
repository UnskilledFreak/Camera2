using System.Linq;
using IPA.Loader;
using UnityEngine;

namespace Camera2.Utils;

internal static class NalulunaAvatarsUtil
{
    // Please Naluluna, get your stuff together... it's the third time I have to adapt fixes for stuff you caused.
    // This fix searches your platform light and disables it on a Vivify map, if the cams setting is set to.
    // This prevents shaders to go full bloom on vivify maps which should be transparent instead.
    // If you want to make sure _which_ Camera2 variant is running, use Plugin.ImModded because this one does support transparency!
    private const string PluginId = "NalulunaAvatars";
    private const string PlatformLightName = "PlatformLight";
    private const string AvatarLightName = "VRMLight";
    private const float SearchInterval = 1f;

    private static bool? _isInstalled;
    private static Light _platformLight;
    private static float _nextSearch;
    
    public static bool IsInstalled => _isInstalled ??= PluginManager.EnabledPlugins.Any(x => x.Id == PluginId);

    public static Light GetPlatformLight()
    {
        if (_platformLight != null)
        {
            return _platformLight;
        }

        if (Time.unscaledTime < _nextSearch)
        {
            return null;
        }

        _nextSearch = Time.unscaledTime + SearchInterval;
        _platformLight = Resources.FindObjectsOfTypeAll<Light>().FirstOrDefault(IsPlatformLight);
        
        return _platformLight;
    }

    private static bool IsPlatformLight(Light light)
    {
        if (light.name != PlatformLightName || light.type != LightType.Directional || light.cullingMask != 1)
        {
            return false;
        }

        var parent = light.transform.parent;
        return parent != null && parent.Find(AvatarLightName) != null;
    }
}