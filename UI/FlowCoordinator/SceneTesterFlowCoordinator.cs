using BeatSaberMarkupLanguage;
using Camera2.Enums;
using Camera2.HarmonyPatches;
using Camera2.Managers;
using Camera2.UI.ViewController;
using HMUI;
using Zenject;

namespace Camera2.UI.FlowCoordinator
{
    internal class SceneTesterFlowCoordinator : HMUI.FlowCoordinator
    {
        internal static SceneTesterFlowCoordinator Instance { get; private set; }
        
        private MainFlowCoordinator _mainFlowCoordinator;
        private SceneViewController _sceneViewController;
        private InitialFlowCoordinator _initialFlowCoordinator;

        [Inject]
        public void Construct(
            MainFlowCoordinator mainFlowCoordinator,
            SceneViewController sceneViewController,
            InitialFlowCoordinator initialFlowCoordinator
        )
        {
            Instance = this;
            
            _mainFlowCoordinator = mainFlowCoordinator;
            _sceneViewController = sceneViewController;
            _initialFlowCoordinator = initialFlowCoordinator;
        }

#if V1_29_1
        public 
#else
        protected
#endif
            override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
            {
                showBackButton = true;
                ProvideInitialViewControllers(_sceneViewController);
            }

            SetTitle("Scene Tester");
        }

        
#if V1_29_1
        public 
#else
        protected
#endif
            override void BackButtonWasPressed(HMUI.ViewController thisTopViewController)
        {
            ScenesManager.SwitchToScene(HookFPFCToggle.isInFPFC ? SceneTypes.FPFC : SceneTypes.Menu);
            _initialFlowCoordinator.DismissFlowCoordinator(this);
        }
    }
}