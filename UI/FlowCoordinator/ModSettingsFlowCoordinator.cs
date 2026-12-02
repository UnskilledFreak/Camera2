using Camera2.UI.ViewController;
using Zenject;

namespace Camera2.UI.FlowCoordinator
{
    internal class ModSettingsFlowCoordinator : HMUI.FlowCoordinator
    {
        private InitialFlowCoordinator _initialFlowCoordinator;
        private ModSettingsViewController _modSettingsViewController;

        [Inject]
        public void Construct(
            InitialFlowCoordinator initialFlowCoordinator,
            ModSettingsViewController modSettingsViewController
        )
        {
            _initialFlowCoordinator = initialFlowCoordinator;
            _modSettingsViewController = modSettingsViewController;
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
                ProvideInitialViewControllers(_modSettingsViewController);
            }

            SetTitle(Plugin.Name + " Settings");
        }
        
#if V1_29_1
        public
#else
        protected
#endif
            override void BackButtonWasPressed(HMUI.ViewController topViewController)
        {
            _initialFlowCoordinator.DismissFlowCoordinator(this);
        }
    }
}