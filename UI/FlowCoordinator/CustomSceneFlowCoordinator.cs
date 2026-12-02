using System.Collections.Generic;
using System.Linq;
using Camera2.Managers;
using Camera2.UI.ViewController;
using JetBrains.Annotations;
using UnityEngine;
using Zenject;

namespace Camera2.UI.FlowCoordinator
{
    internal class CustomSceneFlowCoordinator : HMUI.FlowCoordinator
    {
        private const string DefaultTitle = "Custom Scenes";
        private const string NewSceneName = "New Scene";

        internal static CustomSceneFlowCoordinator Instance { get; private set; }

        private InitialFlowCoordinator _initialFlowCoordinator;
        private CustomSceneListViewController _listViewController;
        private CustomSceneSettingsViewController _settingsViewController;
        private bool _isLive;

        internal string CurrentScene { get; private set; }
        internal bool TestLive { get; private set; }

        internal List<string> CurrentCams => CurrentScene != null && Scenes.TryGetValue(CurrentScene, out var cams) ? cams : null;

        private static Dictionary<string, List<string>> Scenes => ScenesManager.Settings.CustomScenes;
        private static Dictionary<KeyCode, string> Bindings => ScenesManager.Settings.CustomSceneBindings;

        [Inject]
        [UsedImplicitly]
        public void Construct(
            InitialFlowCoordinator initialFlowCoordinator,
            CustomSceneListViewController listViewController,
            CustomSceneSettingsViewController settingsViewController
        )
        {
            Instance = this;

            _initialFlowCoordinator = initialFlowCoordinator;
            _listViewController = listViewController;
            _settingsViewController = settingsViewController;
        }

        internal static KeyCode GetKey(string scene)
        {
            foreach (var binding in Bindings)
            {
                if (binding.Value == scene)
                {
                    return binding.Key;
                }
            }

            return KeyCode.None;
        }

        internal static string GetKeyOwner(KeyCode key)
        {
            return Bindings.TryGetValue(key, out var owner) && Scenes.ContainsKey(owner) ? owner : null;
        }

        internal void SelectScene(string scene)
        {
            if (CurrentScene == scene)
            {
                return;
            }

            CurrentScene = scene;
            UpdateTitle();
            _settingsViewController.Refresh();
            ApplyLiveState();
        }

        internal void AddScene()
        {
            var name = GetUniqueName(NewSceneName);

            Scenes.Add(name, new List<string>());
            CurrentScene = name;
            ScenesChanged();
        }

        internal void DuplicateScene()
        {
            var cams = CurrentCams;
            if (cams == null)
            {
                return;
            }

            var name = GetUniqueName(CurrentScene + " Duplicate");

            Scenes.Add(name, new List<string>(cams));
            CurrentScene = name;
            ScenesChanged();
        }

        internal void DeleteScene()
        {
            if (CurrentScene == null || !Scenes.Remove(CurrentScene))
            {
                return;
            }

            RemoveBindings(CurrentScene);
            CurrentScene = Scenes.Keys.FirstOrDefault();
            ScenesChanged();
        }

        internal bool RenameScene(string newName)
        {
            newName = newName?.Trim();
            if (CurrentScene == null || string.IsNullOrEmpty(newName) || newName == CurrentScene || Scenes.ContainsKey(newName))
            {
                return false;
            }

            var oldName = CurrentScene;

            ScenesManager.Settings.CustomScenes = Scenes.ToDictionary(x => x.Key == oldName ? newName : x.Key, x => x.Value);
            foreach (var key in Bindings.Where(x => x.Value == oldName).Select(x => x.Key).ToList())
            {
                Bindings[key] = newName;
            }

            CurrentScene = newName;
            ScenesChanged();

            return true;
        }

        internal bool SetKey(KeyCode key)
        {
            if (CurrentScene == null)
            {
                return false;
            }

            if (key != KeyCode.None)
            {
                var owner = GetKeyOwner(key);
                if (owner != null && owner != CurrentScene)
                {
                    return false;
                }
            }

            RemoveBindings(CurrentScene);
            if (key != KeyCode.None)
            {
                Bindings[key] = CurrentScene;
            }

            Save();
            _listViewController.RefreshCells();

            return true;
        }

        internal void ToggleCamera(string camName)
        {
            var cams = CurrentCams;
            if (cams == null)
            {
                return;
            }

            if (!cams.Remove(camName))
            {
                cams.Add(camName);
            }

            Save();
            _listViewController.RefreshCells();
            ApplyLiveState();
        }

        internal void SetTestLive(bool testLive)
        {
            if (TestLive == testLive)
            {
                return;
            }

            TestLive = testLive;
            ApplyLiveState();
        }

        private static void RemoveBindings(string scene)
        {
            foreach (var key in Bindings.Where(x => x.Value == scene).Select(x => x.Key).ToList())
            {
                Bindings.Remove(key);
            }
        }

        private static string GetUniqueName(string name)
        {
            var nameToUse = name;
            var i = 2;

            while (Scenes.ContainsKey(nameToUse))
            {
                nameToUse = $"{name} {i++}";
            }

            return nameToUse;
        }

        private static void Save()
        {
            ScenesManager.Settings.Save();
            MenuButtonManager.ScenesSwitchUI.Update();
        }

        private void ScenesChanged()
        {
            Save();
            UpdateTitle();
            _listViewController.Refresh();
            _settingsViewController.Refresh();
            ApplyLiveState();
        }

        private void UpdateTitle()
        {
            SetTitle(CurrentScene ?? DefaultTitle);
        }

        private void ApplyLiveState(bool forceNormalScene = false)
        {
            var cams = TestLive ? CurrentCams : null;
            if (cams != null && cams.Any(x => CamManager.GetCameraByName(x) != null))
            {
                ScenesManager.SwitchToCustomScene(CurrentScene);
                _isLive = true;
                return;
            }

            if (!_isLive && !forceNormalScene)
            {
                return;
            }

            _isLive = false;
            ScenesManager.LoadGameScene(forceReload: true);
        }

#if V1_29_1
        public
#else
        protected
#endif
            override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (CurrentScene == null || !Scenes.ContainsKey(CurrentScene))
            {
                CurrentScene = Scenes.Keys.FirstOrDefault();
            }

            if (firstActivation)
            {
                showBackButton = true;
                ProvideInitialViewControllers(_settingsViewController, _listViewController);
            }
            else
            {
                _listViewController.Refresh();
                _settingsViewController.Refresh();
            }

            UpdateTitle();
            ApplyLiveState(true);
        }

#if V1_29_1
        public
#else
        protected
#endif
            override void BackButtonWasPressed(HMUI.ViewController topViewController)
        {
            _isLive = false;
            ScenesManager.LoadGameScene(forceReload: true);
            _initialFlowCoordinator.DismissFlowCoordinator(this);
        }
    }
}