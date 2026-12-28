using HarmonyLib;
using UnityEngine;

namespace StacklandsTouchscreen
{
    /// <summary>
    /// Remembers what the finger last touched, so its text stays up until the next touch. On its
    /// own the game hovers whatever is at the centre of the screen when no finger is down, or
    /// whatever has scrolled under the mouse pointer.
    /// </summary>
    internal static class TouchHover
    {
        internal static bool HasPosition { get; private set; }
        internal static Vector2 Position { get; private set; }
        internal static bool StartedOnUI { get; private set; }

        internal static CustomButton? Button;
        internal static GameObject? UIObject;
        internal static Draggable? Draggable;
        internal static Interactable? Interactable;
        internal static Hoverable? Hoverable;

        internal static bool IsActive => TouchMode.IsTouchScheme && HasPosition;
        internal static bool FingerDown => InputController.instance.InputCount > 0;

        internal static void Track(InputController input)
        {
            if (!TouchMode.IsTouchScheme)
            {
                Clear();
                return;
            }
            if (input.InputCount == 0) return;

            Position = input.GetInputPosition(0);
            HasPosition = true;
            if (input.GetInputBegan(0) && GameCanvas.instance != null)
            {
                StartedOnUI = GameCanvas.instance.PositionIsOverUI(Position);
            }
        }

        internal static bool IsShown(Component? component)
        {
            return component != null && component.gameObject.activeInHierarchy;
        }

        private static void Clear()
        {
            HasPosition = false;
            StartedOnUI = false;
            Button = null;
            UIObject = null;
            ClearBoard();
        }

        internal static void ClearBoard()
        {
            Draggable = null;
            Interactable = null;
            Hoverable = null;
        }
    }

    [HarmonyPatch(typeof(InputController), "Update")]
    internal static class TrackTouchPatch
    {
        private static void Postfix(InputController __instance) => TouchHover.Track(__instance);
    }

    /// <summary>The mouse pointer can lag behind the finger, so use the finger's own position.</summary>
    [HarmonyPatch(typeof(InputController), nameof(InputController.ClampedMousePosition))]
    internal static class PointAtFingerPatch
    {
        private static void Postfix(ref Vector2 __result)
        {
            if (TouchHover.IsActive) __result = TouchHover.Position;
        }
    }

    [HarmonyPatch(typeof(GameCanvas), "UpdateCustomButtonHovered")]
    internal static class KeepTouchedButtonPatch
    {
        private static void Postfix(ref CustomButton? ___previousHovered)
        {
            if (!TouchHover.IsActive) return;

            var hovered = ___previousHovered != null && ___previousHovered.IsHovered ? ___previousHovered : null;
            if (TouchHover.FingerDown)
            {
                TouchHover.Button = hovered;
                return;
            }

            if (hovered != null) hovered.IsHovered = false;
            if (!TouchHover.IsShown(TouchHover.Button)) return;
            TouchHover.Button!.IsHovered = true;
            ___previousHovered = TouchHover.Button;
        }
    }

    [HarmonyPatch(typeof(GameCanvas), "UpdateMouseOverObject")]
    internal static class KeepTouchedUIObjectPatch
    {
        private static void Postfix(GameCanvas __instance)
        {
            if (!TouchHover.IsActive) return;

            if (TouchHover.FingerDown)
            {
                TouchHover.UIObject = __instance.MouseOverObject;
                return;
            }

            var touched = TouchHover.UIObject;
            __instance.MouseOverObject = touched != null && touched.activeInHierarchy ? touched : null;
        }
    }

    [HarmonyPatch(typeof(WorldManager), "Update")]
    internal static class KeepTouchedCardPatch
    {
        private static void Prefix(out (string Title, string Text) __state)
        {
            __state = (GameScreen.InfoBoxTitle, GameScreen.InfoBoxText);
        }

        private static void Postfix(WorldManager __instance, (string Title, string Text) __state)
        {
            if (!TouchMode.IsTouchScheme) return;

            if (TouchHover.FingerDown && !TouchHover.StartedOnUI)
            {
                // Dropping a card clears it before this runs, so keep what the touch was on.
                if (InputController.instance.GetInputEnded(0)) return;

                // A card being dragged is not hovered itself, but it is what the finger is on.
                TouchHover.Draggable = __instance.DraggingDraggable != null
                    ? __instance.DraggingDraggable
                    : __instance.HoveredDraggable;
                TouchHover.Interactable = __instance.HoveredInteractable;
                TouchHover.Hoverable = __instance.CurrentHoverable;
                return;
            }
            if (TouchHover.FingerDown) TouchHover.ClearBoard();

            // Drop what the game found under the screen centre or behind the panel being touched.
            __instance.HoveredDraggable = TouchHover.IsShown(TouchHover.Draggable) ? TouchHover.Draggable : null;
            __instance.HoveredInteractable = TouchHover.IsShown(TouchHover.Interactable) ? TouchHover.Interactable : null;
            __instance.CurrentHoverable = TouchHover.IsShown(TouchHover.Hoverable) ? TouchHover.Hoverable : null;
            (GameScreen.InfoBoxTitle, GameScreen.InfoBoxText) = __state;

            if (__instance.HoveredInteractable != null)
            {
                GameScreen.InfoBoxTitle = __instance.HoveredInteractable.name;
                GameScreen.InfoBoxText = __instance.HoveredInteractable.GetTooltipText();
            }
            if (__instance.CurrentHoverable != null)
            {
                GameScreen.InfoBoxTitle = __instance.CurrentHoverable.GetTitle();
                GameScreen.InfoBoxText = __instance.CurrentHoverable.GetDescription();
            }
        }
    }
}
