using System;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.Enums;
using Camera2.MovementScript;
using Camera2.UI.FlowCoordinator;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;

namespace Camera2.UI.ViewController;

[ViewDefinition("Camera2.UI.Views.ScriptStepSettings.bsml")]
[HotReload(RelativePathToLayout = "../Views/ScriptStepSettings.bsml")]
internal class ScriptStepSettingsViewController : BSMLAutomaticViewController
{
    private static readonly string[] StepProperties =
    [
        nameof(PosX), nameof(PosY), nameof(PosZ),
        nameof(RotX), nameof(RotY), nameof(RotZ),
        nameof(Fov), nameof(Duration), nameof(HoldTime),
        nameof(Eased), nameof(IgnoreRotation), nameof(SmoothRotation), nameof(EnableFakeZoom),
        nameof(RandomEnabled), nameof(RandomRotation),
        nameof(RandomBoundaryX), nameof(RandomBoundaryY), nameof(RandomBoundaryZ)
    ];

    private static MovementScriptEditorFlowCoordinator Coordinator => MovementScriptEditorFlowCoordinator.Instance;

    [CanBeNull]
    private static ScriptFrame Step => Coordinator?.CurrentStep;

    private bool _isRefreshing;

#pragma warning disable CS0649 // Field is never assigned to, and will always have its default value

    [UsedImplicitly]
    [UIComponent("emptyHint")]
    public TextMeshProUGUI emptyHint;

#pragma warning restore CS0649 // Field is never assigned to, and will always have its default value

    [UsedImplicitly]
    internal float PosX
    {
        get => Step?.Position.x ?? 0f;
        set => SetPosition(0, value);
    }

    [UsedImplicitly]
    internal float PosY
    {
        get => Step?.Position.y ?? 0f;
        set => SetPosition(1, value);
    }

    [UsedImplicitly]
    internal float PosZ
    {
        get => Step?.Position.z ?? 0f;
        set => SetPosition(2, value);
    }

    [UsedImplicitly]
    internal float RotX
    {
        get => Step?.RotationEuler.x ?? 0f;
        set => SetRotation(0, value);
    }

    [UsedImplicitly]
    internal float RotY
    {
        get => Step?.RotationEuler.y ?? 0f;
        set => SetRotation(1, value);
    }

    [UsedImplicitly]
    internal float RotZ
    {
        get => Step?.RotationEuler.z ?? 0f;
        set => SetRotation(2, value);
    }

    [UsedImplicitly]
    internal float Fov
    {
        get => Step?.FOV ?? 0f;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.FOV = value;
                Coordinator.StepValueChanged(true);
            }
        }
    }

    [UsedImplicitly]
    internal float Duration
    {
        get => Step?.Duration ?? 0f;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.Duration = value;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    [UsedImplicitly]
    internal float HoldTime
    {
        get => Step?.HoldTime ?? 0f;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.HoldTime = value;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    [UsedImplicitly]
    internal bool Eased
    {
        get => (Step?.Transition ?? MoveType.Linear) == MoveType.Eased;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.Transition = value ? MoveType.Eased : MoveType.Linear;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    [UsedImplicitly]
    internal bool IgnoreRotation
    {
        get => Step?.OnFollowerIgnoreRotation ?? false;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.OnFollowerIgnoreRotation = value;
                Coordinator.StepValueChanged(true);
            }
        }
    }

    [UsedImplicitly]
    internal bool SmoothRotation
    {
        get => Step?.OnFollowerSmoothRotation ?? false;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.OnFollowerSmoothRotation = value;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    [UsedImplicitly]
    internal bool RandomEnabled
    {
        get => Step?.RandomPosition.Enabled ?? false;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.RandomPosition.Enabled = value;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    [UsedImplicitly]
    internal bool RandomRotation
    {
        get => Step?.RandomPosition.FollowRotation ?? false;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.RandomPosition.FollowRotation = value;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    [UsedImplicitly]
    internal float RandomBoundaryX
    {
        get => Step?.RandomPosition.Boundary.x ?? 0f;
        set => UpdateRandomBoundary(x: value);
    }

    [UsedImplicitly]
    internal float RandomBoundaryY
    {
        get => Step?.RandomPosition.Boundary.y ?? 0f;
        set => UpdateRandomBoundary(y: value);
    }

    [UsedImplicitly]
    internal float RandomBoundaryZ
    {
        get => Step?.RandomPosition.Boundary.z ?? 0f;
        set => UpdateRandomBoundary(z: value);
    }

    [UIAction("#post-parse")]
    [UsedImplicitly]
    internal void Refresh()
    {
        if (emptyHint == null)
        {
            return;
        }

        var hasStep = Step != null;
        emptyHint.gameObject.SetActive(!hasStep);
        emptyHint.text = Coordinator.CurrentScript == null
            ? "Add a Movement Script on the left to get started"
            : "This script has no steps yet, add one on the right";

        _isRefreshing = true;
        try
        {
            foreach (var property in StepProperties)
            {
                NotifyPropertyChanged(property);
            }
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    [UIAction("FormatThreeDecimals")]
    [UsedImplicitly]
    public string FormatThreeDecimals(float value) => value.ToString("N3");

    [UIAction("ResetPosX")]
    [UsedImplicitly]
    private void ResetPosX() => ResetValue(nameof(PosX), () => SetPosition(0, 0f));

    [UIAction("ResetPosY")]
    [UsedImplicitly]
    private void ResetPosY() => ResetValue(nameof(PosY), () => SetPosition(1, 0f));

    [UIAction("ResetPosZ")]
    [UsedImplicitly]
    private void ResetPosZ() => ResetValue(nameof(PosZ), () => SetPosition(2, 0f));

    [UIAction("ResetRotX")]
    [UsedImplicitly]
    private void ResetRotX() => ResetValue(nameof(RotX), () => SetRotation(0, 0f));

    [UIAction("ResetRotY")]
    [UsedImplicitly]
    private void ResetRotY() => ResetValue(nameof(RotY), () => SetRotation(1, 0f));

    [UIAction("ResetRotZ")]
    [UsedImplicitly]
    private void ResetRotZ() => ResetValue(nameof(RotZ), () => SetRotation(2, 0f));

    [UsedImplicitly]
    internal bool EnableFakeZoom
    {
        get => Step?.OnFollowerEnableFakeZoom ?? false;
        set
        {
            if (CanApply() && Step != null)
            {
                Step.OnFollowerEnableFakeZoom = value;
                Coordinator.StepValueChanged(false);
            }
        }
    }

    private bool CanApply() => !_isRefreshing && Step != null;

    private void SetPosition(int axis, float value)
    {
        if (!CanApply() || Step == null)
        {
            return;
        }

        var position = Step.Position;
        position[axis] = value;
        Step.Position = position;
        Coordinator.StepValueChanged(true);
    }

    private void SetRotation(int axis, float value)
    {
        if (!CanApply() || Step == null)
        {
            return;
        }

        var rotation = Step.RotationEuler;
        rotation[axis] = value;
        Step.RotationEuler = rotation;
        Coordinator.StepValueChanged(true);
    }

    private void UpdateRandomBoundary(float? x = null, float? y = null, float? z = null)
    {
        if (Step == null || !CanApply())
        {
            return;
        }

        _isRefreshing = true;

        Step.RandomPosition.Boundary = new Vector3(
            Mathf.Max(x ?? Step.RandomPosition.Boundary.x, .001f),
            Mathf.Max(y ?? Step.RandomPosition.Boundary.y, .001f),
            Mathf.Max(z ?? Step.RandomPosition.Boundary.z, .001f)
        );

        try
        {
            if (x != null)
            {
                NotifyPropertyChanged(nameof(RandomBoundaryX));
            }

            if (y != null)
            {
                NotifyPropertyChanged(nameof(RandomBoundaryY));
            }

            if (z != null)
            {
                NotifyPropertyChanged(nameof(RandomBoundaryZ));
            }
        }
        finally
        {
            _isRefreshing = false;
        }

        Coordinator.StepValueChanged(false);
    }

    private void ResetValue(string property, Action action)
    {
        action();

        _isRefreshing = true;
        try
        {
            NotifyPropertyChanged(property);
        }
        finally
        {
            _isRefreshing = false;
        }
    }
}