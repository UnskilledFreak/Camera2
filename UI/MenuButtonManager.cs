using System;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.MenuButtons;
using Camera2.UI.FlowCoordinator;
using HMUI;
using Zenject;

namespace Camera2.UI;

// ReSharper disable once ClassNeverInstantiated.Global
internal class MenuButtonManager : IInitializable, IDisposable
{
    private readonly MainFlowCoordinator _mainFlowCoordinator;
    private readonly InitialFlowCoordinator _initialFlowCoordinator;
    private readonly MenuButtons _menuButtons;
    private readonly MenuButton _menuButtonInitial;
    
    internal static readonly CustomScenesSwitchUI ScenesSwitchUI = new CustomScenesSwitchUI();
    
#if !PRE_1_37_1
    private static MenuButton _instance;
#endif

#if V1_29_1
    private MenuButtonManager(
        MainFlowCoordinator mainFlowCoordinator,
        InitialFlowCoordinator initialFlowCoordinator
    )
#else
    private MenuButtonManager(
        MainFlowCoordinator mainFlowCoordinator, 
        InitialFlowCoordinator initialFlowCoordinator,
        MenuButtons menuButtons
    )
#endif
    {
        _mainFlowCoordinator = mainFlowCoordinator;
        _initialFlowCoordinator = initialFlowCoordinator;
#if V1_29_1
        _menuButtons = MenuButtons.instance;
#else
        _menuButtons = menuButtons;
#endif

        _menuButtonInitial = new MenuButton(Plugin.Name, "Modded!", () => _mainFlowCoordinator.PresentFlowCoordinatorOrAskForTutorial(_initialFlowCoordinator));

#if !PRE_1_37_1
        _instance = _menuButtonInitial;
#endif
    }

    public void Initialize()
    {
#if PRE_1_37_1
        MenuButtons.instance.RegisterButton(_menuButtonInitial);
#else
        _menuButtons.RegisterButton(_menuButtonInitial);
#endif
#if PRE_1_40_8
        GameplaySetup.instance
#else
        GameplaySetup.Instance
#endif
            .AddTab(Plugin.Name, "Camera2.UI.Views.CustomScenesList.bsml", ScenesSwitchUI);
    }

    public void Dispose()
    {
        _menuButtons.UnregisterButton(_menuButtonInitial);
        
#if PRE_1_40_8
        GameplaySetup.instance
#else
        GameplaySetup.Instance
#endif
            .RemoveTab(Plugin.Name);
    }
}