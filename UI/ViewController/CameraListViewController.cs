using System.Collections.Generic;
using System.Linq;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.Behaviours;
using Camera2.Enums;
using Camera2.Managers;
using HMUI;
using JetBrains.Annotations;
using UnityEngine;
using CameraType = Camera2.Enums.CameraType;

namespace Camera2.UI.ViewController
{
    [ViewDefinition("Camera2.UI.Views.CameraList.bsml")]
    [HotReload(RelativePathToLayout = "../Views/CameraList.bsml")]
    internal class CameraListViewController : BSMLAutomaticViewController
    {
        private List<object> Cams => ListDataOrdered.ToList<object>();

        private readonly List<CamListCellWrapper> _listData = new List<CamListCellWrapper>();
        
#pragma warning disable CS0649 // Field is never assigned to, and will always have its default value
        
        [UsedImplicitly]
        [UIComponent("deleteButton")]
        public NoTransitionsButton deleteButton;

        [UsedImplicitly]
        [UIComponent("camList")]
        public CustomCellListTableData list;
        
#pragma warning restore CS0649 // Field is never assigned to, and will always have its default value
        
        public IEnumerable<CamListCellWrapper> ListDataOrdered => _listData.OrderByDescending(x => x.Cam.Settings.Layer);

        [UIAction("duplicateCam")]
        public void DuplicateCam()
        {
            var duplicate = CamManager.DuplicateCamera(FlowCoordinator.CameraSettingsFlowCoordinator.Instance.LastSelected);
            _listData.Add(new CamListCellWrapper(duplicate));
            UpdateCamListUI();
            FlowCoordinator.CameraSettingsFlowCoordinator.Instance.ShowSettingsForCam(duplicate);
        }

        private void UpdateCamListUI()
        {
            //var x = Sprite.Create(cam.screenImage.material, new Rect(0, 0, cam.renderTexture.width, cam.renderTexture.width), new Vector2(0.5f, 0.5f));
#if PRE_1_40_8
            list.data = Cams;
            list.tableView.ReloadData();
#else
            list.Data = Cams;
            list.TableView.ReloadData();
#endif
            deleteButton.interactable = _listData.Count > 1;
        }

        [UIAction("#post-parse")]
        internal void Init()
        {
            _listData.Clear();

            _listData.AddRange(CamManager.Cams.Select(x => new CamListCellWrapper(x)));
            UpdateCamListUI();
        }

        [UIAction("SelectCamera")]
        [UsedImplicitly]
        private void SelectCamera(TableView tableView, CamListCellWrapper row) => FlowCoordinator.CameraSettingsFlowCoordinator.Instance.ShowSettingsForCam(row.Cam);

        private static Cam2 GetNewCam(string name)
        {
            var cam = CamManager.AddNewCamera(name);
            cam.Settings.SetViewRect(
                Random.Range(0, 0.2f),
                Random.Range(0, 0.2f),
                1f / 3,
                1f / 3
            );

            return cam;
        }

        private void AddCam(Cam2 cam)
        {
            cam.Settings.ApplyPositionAndRotation();
            cam.Settings.ApplyLayerBitmask();
            cam.UpdateRenderTextureAndView();

            _listData.Insert(0, new CamListCellWrapper(cam));
            UpdateCamListUI();
            FlowCoordinator.CameraSettingsFlowCoordinator.Instance.ShowSettingsForCam(cam);
        }

        [UsedImplicitly]
        private void AddCamDefault() => AddCam(GetNewCam("Unnamed Camera"));

        [UsedImplicitly]
        private void AddCamSideView()
        {
            var cam = CamManager.AddNewCamera("Side View");

            cam.Settings.Type = CameraType.Positionable;
            cam.Settings.FOV = 75;
            cam.Settings.SetViewRect(0, 0, .195f, .395f);
            cam.Settings.TargetPosition = new Vector3(3, 1.2f, 0);
            cam.Settings.TargetRotation = new Vector3(0, -90f, 0);
            cam.Settings.VisibleObjects.Walls = WallVisibility.Hidden;
            cam.Settings.VisibleObjects.Debris = false;
            cam.Settings.VisibleObjects.UI = false;
            cam.Settings.VisibleObjects.Floor = false;
            cam.Settings.VisibleObjects.CutParticles = false;
            cam.Settings.FarZ = 10f;

            AddCam(cam);
        }
        
        [UsedImplicitly]
        private void AddCamBackView()
        {
            var cam = CamManager.AddNewCamera("Back View");

            cam.Settings.Type = CameraType.Positionable;
            cam.Settings.FOV = 42;
            cam.Settings.SetViewRect(0.8f, 0, .2f, .3f);
            cam.Settings.TargetPosition = new Vector3(0, 1.5f, -1.3f);
            cam.Settings.VisibleObjects.Walls = WallVisibility.Hidden;
            cam.Settings.VisibleObjects.Debris = false;
            cam.Settings.VisibleObjects.UI = false;
            cam.Settings.VisibleObjects.Floor = false;
            cam.Settings.VisibleObjects.CutParticles = false;
            cam.Settings.FarZ = 6f;
            cam.Settings.Orthographic = true;

            AddCam(cam);
        }

        [UsedImplicitly]
        private void AddCamThirdPerson()
        {
            var cam = GetNewCam("Static ThirdPerson");

            cam.Settings.Type = CameraType.Positionable;
            cam.Settings.FOV = 75;
            cam.Settings.TargetPosition = new Vector3(1.93f, 2.32f, -2.45f);
            cam.Settings.TargetRotation = new Vector3(16.48f, 335.78f, 0.81f);

            AddCam(cam);
        }

        [UsedImplicitly]
        private void AddCamAvatarFaceCam()
        {
            var cam = GetNewCam("FaceCam");

            cam.Settings.Type = CameraType.FirstPerson;
            cam.Settings.FOV = 75;
            cam.Settings.TargetPosition = new Vector3(0, -0.1f, 0.5f);
            cam.Settings.TargetRotation = new Vector3(0, 180f, 0);

            cam.Settings.SmoothFollow.FollowReplayPosition = false;
            cam.Settings.SmoothFollow.Limits.RotationZ = "0:0";
            cam.Settings.SmoothFollow.Position = 8f;
            cam.Settings.SmoothFollow.Rotation = 3f;

            cam.Settings.VisibleObjects.Avatar = AvatarVisibility.ForceVisibleInFP;
            cam.Settings.VisibleObjects.UI = false;

            AddCam(cam);
        }

        [UsedImplicitly]
        private void AddCamFollowerCam()
        {
            var cam = GetNewCam("Follower Cam");

            cam.Settings.Type = CameraType.Follower;
            cam.Settings.FOV = 75;
            cam.Settings.TargetPosition = new Vector3(1.93f, 2.32f, -2.45f);

            cam.Settings.SmoothFollow.FollowReplayPosition = false;
            cam.Settings.SmoothFollow.Position = 15f;
            cam.Settings.SmoothFollow.Rotation = 6f;
            cam.Settings.SmoothFollow.TargetParent = "";
            cam.Settings.SmoothFollow.PivotingOffset = false;

            cam.Settings.VisibleObjects.Avatar = AvatarVisibility.Visible;

            AddCam(cam);
        }

        [UsedImplicitly]
        private void DeleteCam()
        {
            _listData.Remove(_listData.Find(x => x.Cam == CameraSettingsViewController.CurrentCam));
            CamManager.DeleteCamera(CameraSettingsViewController.CurrentCam);
            UpdateCamListUI();
            FlowCoordinator.CameraSettingsFlowCoordinator.Instance.ShowSettingsForCam(ListDataOrdered.First().Cam);
        }

        private static void ChangeLayer(int diff)
        {
            CameraSettingsViewController.CurrentCam.Settings.Layer += diff;
            FlowCoordinator.CameraSettingsFlowCoordinator.Instance.CameraListViewController.UpdateCamListUI();
            FlowCoordinator.CameraSettingsFlowCoordinator.Instance.ShowSettingsForCam(CameraSettingsViewController.CurrentCam, true);
        }

        [UsedImplicitly]
        private void LayerIncrease() => ChangeLayer(1);
        
        [UsedImplicitly]
        private void LayerDecrease() => ChangeLayer(-1);
    }
}