using Camera2.Handler;
using Camera2.UI;
using Camera2.UI.FlowCoordinator;
using Camera2.UI.ViewController;
using JetBrains.Annotations;
using Zenject;

namespace Camera2.Installers;

[UsedImplicitly]
internal class MenuInstaller : Installer
{
    public override void InstallBindings()
    {
        // view controllers
        Container.Bind<CameraListViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<CameraSettingsViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<CameraMovementSettingsViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<CameraPreviewViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<SceneViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<ScriptListViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<ScriptStepSettingsViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<ScriptStepListViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<ScriptPreviewViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<InitialViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<ChangelogViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<CreditsViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<ModSettingsViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<CustomSceneListViewController>().FromNewComponentAsViewController().AsSingle();
        Container.Bind<CustomSceneSettingsViewController>().FromNewComponentAsViewController().AsSingle();
        
        // flow coordinators
        Container.Bind<CameraSettingsFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        Container.Bind<SceneTesterFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        Container.Bind<MovementScriptEditorFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        Container.Bind<InitialFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        Container.Bind<ModSettingsFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        Container.Bind<CustomSceneFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
        
        // single one alone
        Container.BindInterfacesTo<MenuButtonManager>().AsSingle();
        
        // ugly that this sits here. but it will force Fpfc to behave...
        FpfcHandler.Instance.ForceUpdate();
    }
}