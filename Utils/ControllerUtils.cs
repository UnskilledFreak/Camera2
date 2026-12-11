using UnityEngine.XR;

namespace Camera2.Utils;

internal static class ControllerUtils
{
    public static bool IsPrimaryPressed(XRNode node) => IsPressed(node, CommonUsages.primaryButton);
    public static bool IsSecondaryPressed(XRNode node) => IsPressed(node, CommonUsages.secondaryButton);

    private static bool IsPressed(XRNode node, InputFeatureUsage<bool> usage)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        return device.isValid && device.TryGetFeatureValue(usage, out var pressed) && pressed;
    }
}