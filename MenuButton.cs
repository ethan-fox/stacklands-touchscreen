using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StacklandsTouchscreen
{
    /// <summary>
    /// Adds a button under the moon bar that opens the pause menu, which the game otherwise only
    /// opens with Escape or a controller.
    /// </summary>
    [HarmonyPatch(typeof(GameScreen), "Awake")]
    internal static class MenuButton
    {
        private const string ButtonName = "TouchscreenMenuButton";
        private const float Width = 160f;
        private const float Gap = 5f;

        private static void Postfix(GameScreen __instance) => AddTo(__instance);

        internal static void AddTo(GameScreen screen)
        {
            if (screen.transform.Find(ButtonName) != null) return;

            // Copying the moon bar keeps the game's frame, colours and font.
            var topRight = (RectTransform)screen.GameSpeedButton.transform.parent;
            var button = Object.Instantiate(screen.GameSpeedButton, screen.transform);
            button.name = ButtonName;
            button.transform.SetSiblingIndex(topRight.GetSiblingIndex() + 1);

            var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            foreach (Transform child in button.transform)
            {
                // The frame and the label are all that is needed, not the progress fill or speed icon.
                if (child != label.transform && child.name != "Kader") Remove(child.gameObject);
            }
            Object.DestroyImmediate(button.GetComponent<ShowInfoBox>());
            label.text = "Menu";
            label.alignment = TextAlignmentOptions.Center;

            var height = topRight.rect.height;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(Width, height);
            rect.anchoredPosition = topRight.anchoredPosition + Vector2.down * (height + Gap);

            // Controllers already have a pause button, so leave this out of their navigation.
            button.IsSelectableAction = () => false;
            // This does the same as Escape, including nothing at all during cutscenes.
            button.Clicked += () => WorldManager.instance.TogglePause();
        }

        private static void Remove(GameObject child)
        {
            child.SetActive(false);
            Object.Destroy(child);
        }
    }
}
