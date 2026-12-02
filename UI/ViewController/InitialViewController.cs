using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.UI.FlowCoordinator;
using JetBrains.Annotations;
using Zenject;

namespace Camera2.UI.ViewController
{
    [ViewDefinition("Camera2.UI.Views.InitialView.bsml")]
    [HotReload(RelativePathToLayout = "../Views/InitialView.bsml")]
    internal class InitialViewController : BSMLAutomaticViewController
    {
        internal static InitialViewController Instance { get; private set; }
        
        private MainFlowCoordinator _mainFlowCoordinator;
        private InitialFlowCoordinator _initialFlowCoordinator;
        private CameraSettingsFlowCoordinator _cameraSettingsFlowCoordinator;
        private SceneTesterFlowCoordinator _sceneTesterFlowCoordinator;
        private MovementScriptEditorFlowCoordinator _movementScriptEditorFlowCoordinator;
        private ModSettingsFlowCoordinator _modSettingsFlowCoordinator;
        private CustomSceneFlowCoordinator _customSceneFlowCoordinator;

        [Inject]
        public void Construct(
            MainFlowCoordinator mainFlowCoordinator,
            InitialFlowCoordinator initialFlowCoordinator,
            CameraSettingsFlowCoordinator cameraSettingsFlowCoordinator,
            SceneTesterFlowCoordinator sceneTesterFlowCoordinator,
            MovementScriptEditorFlowCoordinator movementScriptEditorFlowCoordinator,
            ModSettingsFlowCoordinator modSettingsFlowCoordinator,
            CustomSceneFlowCoordinator customSceneFlowCoordinator
        )
        {
            Instance = this;
            
            _mainFlowCoordinator = mainFlowCoordinator;
            _initialFlowCoordinator = initialFlowCoordinator;
            _cameraSettingsFlowCoordinator = cameraSettingsFlowCoordinator;
            _sceneTesterFlowCoordinator = sceneTesterFlowCoordinator;
            _movementScriptEditorFlowCoordinator = movementScriptEditorFlowCoordinator;
            _modSettingsFlowCoordinator = modSettingsFlowCoordinator;
            _customSceneFlowCoordinator = customSceneFlowCoordinator;
        }

        [UsedImplicitly]
        public void InitialMenu1()
        {
            _initialFlowCoordinator.PresentFlowCoordinator(_modSettingsFlowCoordinator);
        }

        [UsedImplicitly]
        public void InitialMenu2()
        {
            _initialFlowCoordinator.PresentFlowCoordinator(_cameraSettingsFlowCoordinator);
        }

        [UsedImplicitly]
        public void InitialMenu3()
        {
            _initialFlowCoordinator.PresentFlowCoordinator(_customSceneFlowCoordinator);
        }

        [UsedImplicitly]
        public void InitialMenu4()
        {
            _initialFlowCoordinator.PresentFlowCoordinator(_movementScriptEditorFlowCoordinator);
        }

        [UsedImplicitly]
        public void InitialMenu5()
        {
            _initialFlowCoordinator.PresentFlowCoordinator(_sceneTesterFlowCoordinator);
        }

        [UsedImplicitly]
        public void InitialMenu6()
        {
            _mainFlowCoordinator.DismissFlowCoordinator(_initialFlowCoordinator);
        }
    }
}