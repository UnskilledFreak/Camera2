using System;
using System.Linq;
using BeatSaberMarkupLanguage;
using Camera2.Behaviours;
using Camera2.Extensions;
using Camera2.Managers;
using Camera2.MovementScript;
using Camera2.UI.ViewController;
using HMUI;
using JetBrains.Annotations;
using UnityEngine;
using Zenject;
using CameraType = Camera2.Enums.CameraType;

namespace Camera2.UI.FlowCoordinator;

internal class MovementScriptEditorFlowCoordinator : HMUI.FlowCoordinator
{
    private const float DefaultStepDuration = 2f;

    internal static MovementScriptEditorFlowCoordinator Instance { get; private set; }

    private ScriptListViewController _scriptListViewController;
    private ScriptStepSettingsViewController _stepSettingsViewController;
    private ScriptStepListViewController _stepListViewController;
    private ScriptPreviewViewController _previewViewController;
    private ScriptPathVisualizer _pathVisualizer;
    private bool _isDirty;
    private InitialFlowCoordinator _initialFlowCoordinator;

    internal Script CurrentScript { get; private set; }
    internal int CurrentStepIndex { get; private set; } = -1;
    internal bool IsPlaying { get; private set; }
    internal bool IsPaused { get; private set; }
    internal static string TestTarget { get; private set; } = "";

    private static bool HasTestTarget => TestTarget.Length > 0;

    [CanBeNull]
    internal ScriptFrame CurrentStep => CurrentScript != null && CurrentStepIndex >= 0 && CurrentStepIndex < CurrentScript.Frames.Count
        ? CurrentScript.Frames[CurrentStepIndex]
        : null;

    private static Cam2 EditorCam => MovementScriptManager.EditorCam;

    [Inject]
    [UsedImplicitly]
    public void Construct(
        ScriptListViewController scriptListViewController,
        ScriptStepSettingsViewController stepSettingsViewController,
        ScriptStepListViewController stepListViewController,
        ScriptPreviewViewController previewViewController,
        InitialFlowCoordinator initialFlowCoordinator
    )
    {
        Instance = this;

        _scriptListViewController = scriptListViewController;
        _stepSettingsViewController = stepSettingsViewController;
        _stepListViewController = stepListViewController;
        _previewViewController = previewViewController;
        _initialFlowCoordinator = initialFlowCoordinator;
    }

    internal void SelectScript(Script script)
    {
        if (CurrentScript == script)
        {
            return;
        }

        StopPlayback();
        SaveIfDirty();
        SetCurrentScript(script);
        RefreshViews();
        ShowCurrentStep();
    }

    internal void AddScript() => SelectScript(MovementScriptManager.AddScript());

    internal void DuplicateScript()
    {
        if (CurrentScript == null)
        {
            return;
        }

        SaveIfDirty();
        SelectScript(MovementScriptManager.DuplicateScript(CurrentScript));
    }

    internal void DeleteScript()
    {
        if (CurrentScript == null)
        {
            return;
        }

        StopPlayback();
        _isDirty = false;
        MovementScriptManager.DeleteScript(CurrentScript);
        SetCurrentScript(GetFirstScript());
        RefreshViews();
        ShowCurrentStep();
    }

    internal bool RenameScript(string newName)
    {
        if (CurrentScript == null)
        {
            return false;
        }

        StopPlayback();
        if (!MovementScriptManager.RenameScript(CurrentScript, newName))
        {
            return false;
        }

        _scriptListViewController.Refresh();
        UpdateTitle();

        return true;
    }

    internal void SetLoop(bool loop)
    {
        if (CurrentScript == null || CurrentScript.Loop == loop)
        {
            return;
        }

        CurrentScript.Loop = loop;
        ScriptSettingChanged();
    }

    internal void SetSyncToSong(bool syncToSong)
    {
        if (CurrentScript == null || CurrentScript.SyncToSong == syncToSong)
        {
            return;
        }

        CurrentScript.SyncToSong = syncToSong;
        ScriptSettingChanged();
    }

    internal void SetTestTarget(string target)
    {
        target = target?.Trim() ?? "";
        if (target == TestTarget)
        {
            return;
        }

        StopPlayback();
        TestTarget = target;
        ShowCurrentStep();
    }

    internal void SelectStep(int index)
    {
        if (CurrentScript == null || index == CurrentStepIndex)
        {
            return;
        }

        StopPlayback();
        CurrentStepIndex = index;
        _stepSettingsViewController.Refresh();
        UpdateTitle();
        UpdatePath();
        ShowCurrentStep();
    }

    internal void AddStep()
    {
        if (CurrentScript == null)
        {
            return;
        }

        var index = CurrentStepIndex + 1;
        var step = CurrentStep?.Clone() ?? new ScriptFrame();
        if (index > 0 && step.Duration <= 0f)
        {
            step.Duration = DefaultStepDuration;
        }

        if (EditorCam != null)
        {
            ApplyEditorCamPose(step);
        }

        StopPlayback();

        CurrentScript.Frames.Insert(index, step);
        CurrentStepIndex = index;
        StepsChanged();
    }

    internal void DeleteStep()
    {
        if (CurrentStep == null)
        {
            return;
        }

        StopPlayback();
        CurrentScript.Frames.RemoveAt(CurrentStepIndex);
        CurrentStepIndex = Math.Min(CurrentStepIndex, CurrentScript.Frames.Count - 1);
        StepsChanged();
    }

    internal void MoveStep(int direction)
    {
        var target = CurrentStepIndex + direction;
        if (CurrentStep == null || target < 0 || target >= CurrentScript.Frames.Count)
        {
            return;
        }

        StopPlayback();

        var frames = CurrentScript.Frames;
        (frames[CurrentStepIndex], frames[target]) = (frames[target], frames[CurrentStepIndex]);
        CurrentStepIndex = target;
        StepsChanged();
    }

    internal void StepValueChanged(bool poseChanged)
    {
        if (CurrentStep == null)
        {
            return;
        }

        StopPlayback();
        CurrentScript.PopulateTimes();
        _isDirty = true;
        _stepListViewController.RefreshCells();
        _scriptListViewController.RefreshCells();
        UpdatePath();

        if (poseChanged)
        {
            ShowCurrentStep();
        }
    }

    internal void TakePoseFromEditorCam()
    {
        var step = CurrentStep;
        if (step == null || EditorCam == null)
        {
            return;
        }

        ApplyEditorCamPose(step);
        StopPlayback();
        _stepSettingsViewController.Refresh();
        StepValueChanged(true);
    }

    private void ApplyEditorCamPose(ScriptFrame step)
    {
        if (IsPlaying)
        {
            step.Position = EditorCam.TransformChain.Position;
            step.RotationEuler = EditorCam.TransformChain.Rotation.eulerAngles.ClampToMiddlePointAngles();
        }
        else
        {
            var rotation = EditorCam.Settings.IsFollowerCam()
                ? EditorCam.TransformChain.Rotation.eulerAngles
                : EditorCam.Settings.TargetRotation;

            step.Position = EditorCam.Settings.TargetPosition;
            step.RotationEuler = rotation.ClampToMiddlePointAngles();
        }
    }

    internal void StartPlayback()
    {
        if (EditorCam == null || CurrentScript == null || !CurrentScript.IsPlayable)
        {
            return;
        }

        if (IsPlaying && IsPaused)
        {
            SetPaused(false);
            return;
        }

        MovementScriptManager.StopScript(EditorCam);
        SetEditorCamFollower(HasTestTarget);
        EditorCam.Settings.MovementScript.ScriptList = [CurrentScript.Name];
        IsPlaying = true;
        IsPaused = false;
    }

    internal void TogglePause()
    {
        if (IsPlaying && EditorCam != null)
        {
            SetPaused(!IsPaused);
        }
    }

    private void SetPaused(bool isPaused)
    {
        IsPaused = isPaused;
        MovementScriptManager.SetScriptPaused(EditorCam, isPaused);
    }

    internal void StopPlayback()
    {
        if (!IsPlaying)
        {
            return;
        }

        IsPlaying = false;
        IsPaused = false;

        if (EditorCam == null)
        {
            return;
        }

        EditorCam.Settings.MovementScript.ScriptList = [];
        MovementScriptManager.StopScript(EditorCam);
        ShowCurrentStep();
    }

    private void SetCurrentScript(Script script)
    {
        CurrentScript = script;
        CurrentStepIndex = script != null && script.Frames.Count > 0 ? 0 : -1;
    }

    private static Script GetFirstScript() => MovementScriptManager.MovementScripts.OrderBy(x => x.Name).FirstOrDefault();

    private void ScriptSettingChanged()
    {
        CurrentScript.Save();
        _isDirty = false;
        _scriptListViewController.RefreshCells();
        UpdatePath();
    }

    private void StepsChanged()
    {
        CurrentScript.PopulateTimes();
        CurrentScript.Save();
        _isDirty = false;

        _stepListViewController.Refresh();
        _stepSettingsViewController.Refresh();
        _scriptListViewController.RefreshCells();
        UpdateTitle();
        UpdatePath();
        ShowCurrentStep();
    }

    private void SaveIfDirty()
    {
        if (!_isDirty || CurrentScript == null)
        {
            return;
        }

        CurrentScript.Save();
        _isDirty = false;
    }

    private void RefreshViews()
    {
        _scriptListViewController.Refresh();
        _stepListViewController.Refresh();
        _stepSettingsViewController.Refresh();
        UpdateTitle();
        UpdatePath();
    }

    private void UpdatePath()
    {
        if (_pathVisualizer != null)
        {
            _pathVisualizer.Show(CurrentScript, CurrentStepIndex);
        }
    }

    private void UpdateTitle()
    {
        var cardTitle = "";
        if (CurrentScript != null)
        {
            cardTitle = $"{CurrentScript.Name}";
        }

        if (CurrentStep != null)
        {
            cardTitle += $" | Step {CurrentStepIndex + 1} / {CurrentScript.Frames.Count}";
        }

        SetTitle(cardTitle);
    }

    private void ShowCurrentStep()
    {
        var step = CurrentStep;
        if (step == null || EditorCam == null)
        {
            return;
        }

        var isFollower = HasTestTarget && step.OnFollowerIgnoreRotation;
        SetEditorCamFollower(isFollower);

        EditorCam.Settings.TargetPosition = step.Position;
        if (!isFollower)
        {
            EditorCam.Settings.TargetRotation = step.RotationEuler;
        }

        EditorCam.Settings.FOV = GetFovAtCurrentStep();
        EditorCam.Settings.ApplyPositionAndRotation();
    }

    private static void SetEditorCamFollower(bool isFollower)
    {
        var settings = EditorCam.Settings;
        var target = isFollower ? TestTarget : "";

        if (settings.SmoothFollow.TargetParent != target)
        {
            settings.SmoothFollow.TargetParent = target;
            settings.ParentReset();
        }

        if (isFollower)
        {
            settings.TargetRotation = Vector3.zero;
        }

        var type = isFollower ? CameraType.Follower : CameraType.Positionable;
        if (settings.Type == type)
        {
            return;
        }

        settings.Type = type;
        EditorCam.Transformer.Rotation = Quaternion.identity;
    }

    private float GetFovAtCurrentStep()
    {
        for (var i = CurrentStepIndex; i >= 0; i--)
        {
            if (CurrentScript.Frames[i].FOV > 0f)
            {
                return CurrentScript.Frames[i].FOV;
            }
        }

        return MovementScriptManager.EditorCamFov;
    }

#if V1_29_1
    public
#else
    protected
#endif
        override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
    {
        MovementScriptManager.CreateEditorCam();
        if (_pathVisualizer == null)
        {
            _pathVisualizer = ScriptPathVisualizer.Create(EditorCam);
        }

        if (CurrentScript == null || !MovementScriptManager.MovementScripts.Contains(CurrentScript))
        {
            SetCurrentScript(GetFirstScript());
        }

        if (firstActivation)
        {
            showBackButton = true;
            ProvideInitialViewControllers(_stepSettingsViewController, _scriptListViewController, _stepListViewController, _previewViewController);
        }
        else
        {
            _scriptListViewController.Refresh();
            _stepListViewController.Refresh();
            _stepSettingsViewController.Refresh();
        }

        UpdateTitle();
        UpdatePath();
        ShowCurrentStep();
    }

#if V1_29_1
    public
#else
    protected
#endif
        override void BackButtonWasPressed(HMUI.ViewController topViewController)
    {
        StopPlayback();
        SaveIfDirty();
        _previewViewController.Clear();
        MovementScriptManager.DestroyEditorCam();
        _pathVisualizer = null;
        ScenesManager.LoadGameScene(forceReload: true);
        _initialFlowCoordinator.DismissFlowCoordinator(this);
    }
}