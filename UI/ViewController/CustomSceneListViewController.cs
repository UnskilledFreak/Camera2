using System.Collections.Generic;
using System.Linq;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.Extensions;
using Camera2.Managers;
using Camera2.UI.FlowCoordinator;
using HMUI;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;

namespace Camera2.UI.ViewController
{
    [ViewDefinition("Camera2.UI.Views.CustomSceneList.bsml")]
    [HotReload(RelativePathToLayout = "../Views/CustomSceneList.bsml")]
    internal class CustomSceneListViewController : BSMLAutomaticViewController
    {
        private static CustomSceneFlowCoordinator Coordinator => CustomSceneFlowCoordinator.Instance;

        private readonly List<SceneCell> _cells = new List<SceneCell>();
        private bool _isRefreshing;

#pragma warning disable CS0649

        [UsedImplicitly]
        [UIComponent("sceneList")]
        public CustomCellListTableData list;

        [UsedImplicitly]
        [UIComponent("duplicateButton")]
        public NoTransitionsButton duplicateButton;

        [UsedImplicitly]
        [UIComponent("deleteButton")]
        public NoTransitionsButton deleteButton;

#pragma warning restore CS0649

        [UsedImplicitly]
        private List<object> Scenes => _cells.ToList<object>();

#if PRE_1_40_8
        private TableView Table => list.tableView;
#else
        private TableView Table => list.TableView;
#endif

        [UsedImplicitly]
        internal bool TestLive
        {
            get => Coordinator != null && Coordinator.TestLive;
            set
            {
                if (!_isRefreshing)
                {
                    Coordinator.SetTestLive(value);
                }
            }
        }

        [UIAction("#post-parse")]
        [UsedImplicitly]
        internal void Refresh()
        {
            if (list == null)
            {
                return;
            }

            _cells.Clear();
            _cells.AddRange(ScenesManager.Settings.CustomScenes.Keys.Select(x => new SceneCell(x)));

#if PRE_1_40_8
            list.data = Scenes;
#else
            list.Data = Scenes;
#endif
            Table.ReloadData();
            SelectCurrentCell();

            var hasScene = Coordinator.CurrentScene != null;
            duplicateButton.interactable = hasScene;
            deleteButton.interactable = hasScene;

            _isRefreshing = true;
            try
            {
                NotifyPropertyChanged(nameof(TestLive));
            }
            finally
            {
                _isRefreshing = false;
            }
        }

        internal void RefreshCells()
        {
            foreach (var cell in _cells)
            {
                cell.RefreshTexts();
            }
        }

        private void SelectCurrentCell()
        {
            var index = _cells.FindIndex(x => x.Name == Coordinator.CurrentScene);
            if (index < 0)
            {
                Table.ClearSelection();
                return;
            }

            Table.SelectCellWithIdx(index);
            Table.ScrollToCellWithIdx(index, TableView.ScrollPositionType.Center, false);
        }

        [UIAction("SelectScene")]
        [UsedImplicitly]
        private void SelectScene(TableView tableView, SceneCell row) => Coordinator.SelectScene(row.Name);

        [UIAction("AddScene")]
        [UsedImplicitly]
        private void AddScene() => Coordinator.AddScene();

        [UIAction("DuplicateScene")]
        [UsedImplicitly]
        private void DuplicateScene() => Coordinator.DuplicateScene();

        [UIAction("DeleteScene")]
        [UsedImplicitly]
        private void DeleteScene() => Coordinator.DeleteScene();

        internal class SceneCell
        {
            public string Name { get; }

            [UsedImplicitly]
            private string Key
            {
                get
                {
                    var key = CustomSceneFlowCoordinator.GetKey(Name);

                    return key == KeyCode.None ? "" : key.ToString();
                }
            }

            [UsedImplicitly]
            private string Details
            {
                get
                {
                    if (!ScenesManager.Settings.CustomScenes.TryGetValue(Name, out var cams))
                    {
                        return "";
                    }

                    return cams.Count == 0
                        ? "0 cameras".ToBSMLRed()
                        : $"{cams.Count} {(cams.Count == 1 ? "camera" : "cameras")}";
                }
            }

#pragma warning disable CS0649

            [UIComponent("bgContainer")]
            [UsedImplicitly]
            private ImageView _bg;

            [UIComponent("nameText")]
            [UsedImplicitly]
            private TextMeshProUGUI _nameText;

            [UIComponent("keyText")]
            [UsedImplicitly]
            private TextMeshProUGUI _keyText;

            [UIComponent("detailsText")]
            [UsedImplicitly]
            private TextMeshProUGUI _detailsText;

#pragma warning restore CS0649

            public SceneCell(string name)
            {
                Name = name;
            }

            internal void RefreshTexts()
            {
                if (_nameText == null || _keyText == null || _detailsText == null)
                {
                    return;
                }

                _nameText.text = Name;
                _keyText.text = Key;
                _detailsText.text = Details;
            }

            [UIAction("refresh-visuals")]
            [UsedImplicitly]
            public void Refresh(bool selected, bool highlighted)
            {
                var x = new Color(0, 0, 0, 0.45f);

                if (selected || highlighted)
                {
                    x.a = selected ? 0.9f : 0.6f;
                }

                _bg.color = x;
            }
        }
    }
}