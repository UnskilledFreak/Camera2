using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.Configuration;
using Camera2.Managers;
using JetBrains.Annotations;

namespace Camera2.UI.ViewController;

[ViewDefinition("Camera2.UI.Views.Settings.bsml")]
[HotReload(RelativePathToLayout = "../Views/Settings.bsml")]
internal class ModSettingsViewController : BSMLAutomaticViewController
{
    [UsedImplicitly]
    private bool AutoSwitchFromCustomScene
    {
        get => ScenesManager.Settings.AutoSwitchFromCustom;
        set
        {
            ScenesManager.Settings.AutoSwitchFromCustom = value;
            ScenesManager.Settings.Save();
            CamManager.CompleteReload();
        }
    }

    [UsedImplicitly]
    private float TargetDelayTime
    {
        get => PluginConfig.Instance.TargetParentLookupDelay;
        set => PluginConfig.Instance.TargetParentLookupDelay = value;
    }

    [UsedImplicitly]
    private float NoodleDelayTime
    {
        get => PluginConfig.Instance.NoodleParentLookupDelay;
        set => PluginConfig.Instance.NoodleParentLookupDelay = value;
    }

    [UsedImplicitly]
    private bool EnableCameraSnapping
    {
        get => PluginConfig.Instance.EnableSnapping;
        set => PluginConfig.Instance.EnableSnapping = value;
    }
}