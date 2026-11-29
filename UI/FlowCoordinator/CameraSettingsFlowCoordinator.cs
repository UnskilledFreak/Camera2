using System;
using System.Linq;
using BeatSaberMarkupLanguage;
using Camera2.Behaviours;
using Camera2.Managers;
using Camera2.UI.ViewController;
using HMUI;
using JetBrains.Annotations;
using Zenject;

namespace Camera2.UI.FlowCoordinator
{
    internal class CameraSettingsFlowCoordinator : HMUI.FlowCoordinator
    {
        internal static CameraSettingsFlowCoordinator Instance { get; private set; }

        private MainFlowCoordinator _mainFlowCoordinator;
        private CameraSettingsViewController _cameraSettingsViewController;
        public CameraListViewController CameraListViewController { get; private set; }
        private CameraMovementSettingsViewController _cameraMovementSettingsViewController;
        private CameraPreviewViewController _cameraPreviewViewController;
        private InitialFlowCoordinator _initialFlowCoordinator;

        internal Cam2 LastSelected { get; private set; }
        private bool _isActive;

        [Inject]
        [UsedImplicitly]
        public void Construct(
            MainFlowCoordinator mainFlowCoordinator,
            CameraSettingsViewController cameraSettingsViewController,
            CameraListViewController cameraListViewController,
            CameraMovementSettingsViewController cameraMovementSettingsViewController,
            CameraPreviewViewController cameraPreviewViewController,
            InitialFlowCoordinator initialFlowCoordinator
        )
        {
            Instance = this;

            _mainFlowCoordinator = mainFlowCoordinator;
            _cameraSettingsViewController = cameraSettingsViewController;
            _cameraMovementSettingsViewController = cameraMovementSettingsViewController;
            _cameraPreviewViewController = cameraPreviewViewController;
            CameraListViewController = cameraListViewController;
            _initialFlowCoordinator = initialFlowCoordinator;
        }

        public void UpdateTitle(Cam2 cam)
        {
            SetTitle(cam.Name);
            LastSelected = cam;
        }

        public void ShowSettingsForCam(Cam2 cam, bool reSelect = false)
        {
            if (!_isActive)
            {
                return;
            }

            if (!_cameraSettingsViewController.SetCam(cam) && !reSelect)
            {
                return;
            }

            UpdateTitle(cam);
            _cameraMovementSettingsViewController.SetCam(cam);

            var cellIndex = Array.FindIndex(CameraListViewController.ListDataOrdered.ToArray(), x => x.Cam.Name == cam.Name);
#if PRE_1_40_8
            var table = CameraListViewController.list.tableView;
#else
            var table = CameraListViewController.list.TableView;
#endif
            table.SelectCellWithIdx(cellIndex);
            table.ScrollToCellWithIdx(cellIndex, TableView.ScrollPositionType.Center, false);

            if (reSelect)
            {
                _cameraSettingsViewController.ReselectLastTab();
            }
        }


#if V1_29_1
        public
#else
        protected
#endif
            override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            _isActive = true;

            if (firstActivation)
            {
                showBackButton = true;
                ProvideInitialViewControllers(_cameraSettingsViewController, CameraListViewController, _cameraMovementSettingsViewController, _cameraPreviewViewController);
            }
            else
            {
                if (CameraListViewController != null)
                {
                    CameraListViewController.Init();
                }
                
                if (LastSelected != null)
                {
                    ShowSettingsForCam(LastSelected);
                }
            }
        }


#if V1_29_1
        public
#else
        protected
#endif
            override void BackButtonWasPressed(HMUI.ViewController topViewController)
        {
            _cameraSettingsViewController.SetCam(null);
            _cameraMovementSettingsViewController.SetCam(null);
            ScenesManager.LoadGameScene(forceReload: true);
            _initialFlowCoordinator.DismissFlowCoordinator(this);
            _isActive = false;
        }
    }
}