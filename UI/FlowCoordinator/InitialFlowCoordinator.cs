using BeatSaberMarkupLanguage;
using Camera2.Enums;
using Camera2.HarmonyPatches;
using Camera2.Managers;
using Camera2.UI.ViewController;
using HMUI;
using Zenject;

namespace Camera2.UI.FlowCoordinator
{
    internal class InitialFlowCoordinator : HMUI.FlowCoordinator
    {
        private MainFlowCoordinator _mainFlowCoordinator;
        private InitialViewController _initialViewController;
        private ChangelogViewController _changelogViewController;
        private CreditsViewController _creditsViewController;

        [Inject]
        public void Construct(
            MainFlowCoordinator mainFlowCoordinator,
            InitialViewController initialViewController,
            ChangelogViewController changelogViewController,
            CreditsViewController creditsViewController
        )
        {
            _mainFlowCoordinator = mainFlowCoordinator;
            _initialViewController = initialViewController;
            _changelogViewController = changelogViewController;
            _creditsViewController = creditsViewController;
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
                showBackButton = false;
                ProvideInitialViewControllers(_initialViewController, _changelogViewController, _creditsViewController);
            }

            SetTitle(Plugin.Name + " Main Menu");
        }
    }
}