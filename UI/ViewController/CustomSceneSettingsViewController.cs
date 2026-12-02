using System;
using System.Collections.Generic;
using System.Linq;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.Behaviours;
using Camera2.Extensions;
using Camera2.Managers;
using Camera2.UI.FlowCoordinator;
using HMUI;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;

namespace Camera2.UI.ViewController;

[ViewDefinition("Camera2.UI.Views.CustomSceneSettings.bsml")]
[HotReload(RelativePathToLayout = "../Views/CustomSceneSettings.bsml")]
internal class CustomSceneSettingsViewController : BSMLAutomaticViewController
{
    private const string NoKey = "None";
    private const string GroupAlphanumeric = "Alphanumeric";
    private const string GroupFunction = "Function keys";
    private const string GroupNumpad = "Numpad";
    private const string GroupSymbols = "Symbols";
    private const string GroupJoystick = "Joystick";
    private const string GroupOther = "Other";

    private static readonly List<KeyCode> AllKeys = Enum.GetValues(typeof(KeyCode))
        .Cast<KeyCode>()
        .Distinct()
        .Where(x => x != KeyCode.None && x != KeyCode.F1)
        .ToList();

    [UsedImplicitly]
    private static readonly List<object> KeyGroups = [GroupAlphanumeric, GroupFunction, GroupNumpad, GroupSymbols, GroupJoystick, GroupOther];

    private static CustomSceneFlowCoordinator Coordinator => CustomSceneFlowCoordinator.Instance;

    private readonly List<CamCell> _cells = new();
    private bool _isRefreshing;
    private string _keyGroup = GroupFunction;

#pragma warning disable CS0649

    [UsedImplicitly]
    [UIComponent("sceneSettings")]
    public RectTransform sceneSettings;

    [UsedImplicitly]
    [UIComponent("emptyHint")]
    public TextMeshProUGUI emptyHint;

    [UsedImplicitly]
    [UIComponent("keyHint")]
    public TextMeshProUGUI keyHint;

    [UsedImplicitly]
    [UIComponent("keyDropdown")]
    public RectTransform keyDropdown;

    [UsedImplicitly]
    [UIComponent("camCountText")]
    public TextMeshProUGUI camCountText;

    [UsedImplicitly]
    [UIComponent("camList")]
    public CustomCellListTableData camList;

#pragma warning restore CS0649

    [UsedImplicitly]
    private List<object> Cams => _cells.ToList<object>();

    [UsedImplicitly]
    private List<object> Keys
    {
        get
        {
            var keys = AllKeys.Where(x => GetKeyGroup(x) == _keyGroup).Select(x => (object)x.ToString()).ToList();
            var current = CurrentKey;

            if (current != KeyCode.None && !keys.Contains(current.ToString()))
            {
                keys.Insert(0, current.ToString());
            }

            keys.Insert(0, NoKey);

            return keys;
        }
    }

    private static KeyCode CurrentKey
    {
        get
        {
            var scene = Coordinator?.CurrentScene;

            return scene == null ? KeyCode.None : CustomSceneFlowCoordinator.GetKey(scene);
        }
    }

#if PRE_1_40_8
    private TableView Table => camList.tableView;
#else
    private TableView Table => camList.TableView;
#endif

    [UsedImplicitly]
    internal string SceneName
    {
        get => Coordinator?.CurrentScene ?? "";
        set
        {
            if (_isRefreshing)
            {
                return;
            }

            if (!Coordinator.RenameScene(value))
            {
                NotifySettings();
            }
        }
    }

    [UsedImplicitly]
    internal string KeyGroup
    {
        get => _keyGroup;
        set
        {
            if (_isRefreshing || _keyGroup == value)
            {
                return;
            }

            _keyGroup = value;
            UpdateKeyChoices();
        }
    }

    [UsedImplicitly]
    internal string KeyName
    {
        get
        {
            var key = CurrentKey;

            return key == KeyCode.None ? NoKey : key.ToString();
        }
        set
        {
            if (_isRefreshing)
            {
                return;
            }

            var key = Enum.TryParse(value, out KeyCode parsed) ? parsed : KeyCode.None;
            if (Coordinator.SetKey(key))
            {
                keyHint.text = "";
                return;
            }

            keyHint.text = $"{key} is already used by '{CustomSceneFlowCoordinator.GetKeyOwner(key)}'";
            NotifySettings();
        }
    }

    [UIAction("#post-parse")]
    [UsedImplicitly]
    internal void Refresh()
    {
        if (camList == null)
        {
            return;
        }

        var cams = Coordinator.CurrentCams;
        var hasScene = cams != null;

        sceneSettings.gameObject.SetActive(hasScene);
        emptyHint.gameObject.SetActive(!hasScene);
        emptyHint.text = "Add a Custom Scene on the left to get started";
        keyHint.text = "";

        _cells.Clear();
        if (hasScene)
        {
            _cells.AddRange(CamManager.Cams
                .Where(x => x != null && !x.IsTemporary)
                .OrderByDescending(x => cams.Contains(x.Name))
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Select(x => new CamCell(x)));
        }

#if PRE_1_40_8
        camList.data = Cams;
#else
        camList.Data = Cams;
#endif
        Table.ReloadData();
        UpdateCamCount();

        var key = CurrentKey;
        if (key != KeyCode.None)
        {
            _keyGroup = GetKeyGroup(key);
        }

        UpdateKeyChoices();
    }

    private void UpdateKeyChoices()
    {
        var setting = keyDropdown == null ? null : keyDropdown.GetComponentInChildren<DropDownListSetting>(true);
        if (setting != null)
        {
#if PRE_1_40_8
            setting.values = Keys;
#else
            setting.Values = Keys;
#endif
            setting.UpdateChoices();
        }

        NotifySettings();
    }

    private static string GetKeyGroup(KeyCode key)
    {
        if (key is >= KeyCode.Alpha0 and <= KeyCode.Alpha9 or >= KeyCode.A and <= KeyCode.Z)
        {
            return GroupAlphanumeric;
        }

        var name = key.ToString();
        if (name.Length > 1 && name[0] == 'F' && name.Skip(1).All(char.IsDigit))
        {
            return GroupFunction;
        }

        return key switch
        {
            >= KeyCode.Keypad0 and <= KeyCode.KeypadEquals => GroupNumpad,
            >= KeyCode.Exclaim and <= KeyCode.Slash 
                or >= KeyCode.Colon and <= KeyCode.At 
                or >= KeyCode.LeftBracket and <= KeyCode.BackQuote 
                or >= KeyCode.LeftCurlyBracket and <= KeyCode.Tilde 
                => GroupSymbols,
            _ => name.StartsWith(GroupJoystick, StringComparison.Ordinal) ? GroupJoystick : GroupOther
        };
    }

    private void NotifySettings()
    {
        _isRefreshing = true;
        try
        {
            NotifyPropertyChanged(nameof(SceneName));
            NotifyPropertyChanged(nameof(KeyGroup));
            NotifyPropertyChanged(nameof(KeyName));
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private void UpdateCamCount()
    {
        var count = Coordinator.CurrentCams?.Count ?? 0;

        camCountText.text = $"Cameras in this scene: {count} (click a camera to add or remove it)";
    }

    [UIAction("ToggleCamera")]
    [UsedImplicitly]
    private void ToggleCamera(TableView tableView, CamCell row)
    {
        Coordinator.ToggleCamera(row.Name);
        Table.ClearSelection();
        row.RefreshState();
        UpdateCamCount();
    }

    internal class CamCell
    {
        private static readonly Color IncludedColor = new Color(0.05f, 0.4f, 0.15f);

        private readonly Cam2 _cam;
        private bool _isHighlighted;

        public string Name => _cam.Name;

        private bool IsIncluded => Coordinator?.CurrentCams?.Contains(Name) == true;

        [UsedImplicitly]
        private string State => IsIncluded ? "in scene".ToBSMLGreen() : "";

        [UsedImplicitly]
        private string Details => _cam.Settings.Type.ToString();

#pragma warning disable CS0649

        [UIComponent("bgContainer")]
        [UsedImplicitly]
        private ImageView _bg;

        [UIComponent("stateText")]
        [UsedImplicitly]
        private TextMeshProUGUI _stateText;

#pragma warning restore CS0649

        public CamCell(Cam2 cam)
        {
            _cam = cam;
        }

        internal void RefreshState()
        {
            if (_stateText != null)
            {
                _stateText.text = State;
            }

            ApplyColor();
        }

        [UIAction("refresh-visuals")]
        [UsedImplicitly]
        public void Refresh(bool selected, bool highlighted)
        {
            _isHighlighted = selected || highlighted;
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (_bg == null)
            {
                return;
            }

            var color = IsIncluded ? IncludedColor : Color.black;
            color.a = _isHighlighted ? 0.75f : 0.45f;
            _bg.color = color;
        }
    }
}