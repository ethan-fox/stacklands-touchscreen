using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StacklandsTouchscreen
{
    public class TouchscreenMod : Mod
    {
        private ConfigEntry<bool>? debugLogging;
        private Action<InputEventPtr, InputDevice>? eventHandler;

        public override void Ready()
        {
            debugLogging = Config.GetEntry<bool>("debug_logging", false);
            TouchMode.Log = message =>
            {
                if (debugLogging.Value) Logger.Log(message);
            };

            Harmony.PatchAll(typeof(TouchscreenMod).Assembly);

            eventHandler = TouchMode.OnInputEvent;
            InputSystem.onEvent += eventHandler;

            if (GameScreen.instance != null) MenuButton.AddTo(GameScreen.instance);
            Logger.Log("Ready!");
        }

        private void Update()
        {
            TouchMode.UpdateDragThreshold();
        }

        private void OnDestroy()
        {
            if (eventHandler != null) InputSystem.onEvent -= eventHandler;
        }
    }

    /// <summary>
    /// UI buttons only accept touches while the "Touch" control scheme is active. Windows also
    /// moves the mouse on every touch, which flips the scheme back to "Keyboard&amp;Mouse" and makes
    /// Unity drop the press. This keeps the Touch scheme active for the whole tap.
    /// </summary>
    internal static class TouchMode
    {
        private const string TouchScheme = "Touch";

        // How long after the last touch event mouse input is still assumed to be an echo of it.
        private const float MouseEchoSeconds = 0.75f;

        // Fingers wobble more than a mouse, and the game's 10 px limit turns taps into drags on
        // high-density screens.
        private const float DragThresholdInches = 0.12f;
        private const float FallbackDpi = 96f;

        internal static Action<string> Log = _ => { };

        private static float lastTouchTime = float.NegativeInfinity;
        private static bool echoLogged;
        private static EventSystem? tunedEventSystem;
        private static int originalDragThreshold;

        internal static bool IsTouchScheme =>
            InputController.instance != null &&
            InputController.instance.PlayerInput.currentControlScheme == TouchScheme;

        internal static void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
        {
            if (device is not Touchscreen) return;
            if (!eventPtr.IsA<StateEvent>() && !eventPtr.IsA<DeltaStateEvent>()) return;

            if (!IsMouseEchoExpected()) echoLogged = false;
            lastTouchTime = Time.realtimeSinceStartup;

            // Normally Unity has switched by itself at this point; this covers when it has not.
            // Input events are handled after this callback, so the current press still counts.
            var playerInput = InputController.instance != null ? InputController.instance.PlayerInput : null;
            if (playerInput == null || !playerInput.user.valid) return;
            if (playerInput.currentControlScheme == TouchScheme) return;

            Log($"Switching from {playerInput.currentControlScheme} to {TouchScheme}");
            playerInput.SwitchCurrentControlScheme(TouchScheme, device);
        }

        internal static bool ShouldIgnoreSwitchTo(InputDevice device)
        {
            if (device is not Mouse || !IsMouseEchoExpected()) return false;

            if (!echoLogged)
            {
                echoLogged = true;
                Log("Ignored mouse input caused by a touch");
            }
            return true;
        }

        internal static void UpdateDragThreshold()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null || InputController.instance == null) return;

            if (eventSystem != tunedEventSystem)
            {
                tunedEventSystem = eventSystem;
                originalDragThreshold = eventSystem.pixelDragThreshold;
            }

            var threshold = originalDragThreshold;
            if (InputController.instance.CurrentSchemeIsTouch)
            {
                var dpi = Screen.dpi > 0 ? Screen.dpi : FallbackDpi;
                threshold = Mathf.Max(threshold, Mathf.RoundToInt(dpi * DragThresholdInches));
            }
            if (eventSystem.pixelDragThreshold != threshold) eventSystem.pixelDragThreshold = threshold;
        }

        private static bool IsMouseEchoExpected()
        {
            return Time.realtimeSinceStartup - lastTouchTime < MouseEchoSeconds || IsFingerDown();
        }

        private static bool IsFingerDown()
        {
            // A finger held still sends no events, so the time since the last one is not enough.
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return false;
            foreach (var touch in touchscreen.touches)
            {
                if (touch.press.isPressed) return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerInput), "OnUnpairedDeviceUsed")]
    internal static class KeepTouchSchemePatch
    {
        private static bool Prefix(InputControl control)
        {
            return !TouchMode.ShouldIgnoreSwitchTo(control.device);
        }
    }

    /// <summary>
    /// Idea recipes, quest and Cardopedia text, info boxes and tooltips only appear on hover, which
    /// the game only checks in mouse mode. Running just these checks as if in mouse mode makes a
    /// tap show that text as well as click.
    /// </summary>
    [HarmonyPatch]
    internal static class HoverWhileTouchingPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GameCanvas), "UpdateCustomButtonHovered");
            yield return AccessTools.Method(typeof(ShowInfoBox), "Update");
            yield return AccessTools.Method(typeof(ShowTooltip), "Update");
        }

        private static void Prefix(out bool __state)
        {
            var input = InputController.instance;
            __state = input.CurrentSchemeIsTouch && !input.SchemeOverride.HasValue;
            if (__state) input.SchemeOverride = ControlScheme.KeyboardMouse;
        }

        private static void Finalizer(bool __state)
        {
            if (__state) InputController.instance.SchemeOverride = null;
        }
    }

    [HarmonyPatch(typeof(CustomButton), nameof(CustomButton.OnPointerUp))]
    internal static class LogButtonReleasePatch
    {
        private static void Prefix(CustomButton __instance, bool ___isDown)
        {
            TouchMode.Log($"Released button '{__instance.name}' (counts as click: {___isDown}, " +
                $"scheme: {InputController.instance.CurrentScheme})");
        }
    }
}
