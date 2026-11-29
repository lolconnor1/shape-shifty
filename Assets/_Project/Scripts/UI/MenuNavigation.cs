using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ShapeShifty.UI
{
    // Keyboard and gamepad menus need a button selected to move from, and a mouse click on
    // empty space clears it. Call every frame while a menu's showing: the first time someone
    // navigates with nothing selected, First gets selected.
    public static class MenuNavigation
    {
        public static void KeepSelection(GameObject first)
        {
            var events = EventSystem.current;
            if (events == null || first == null) return;
            var selected = events.currentSelectedGameObject;
            if (selected != null && selected.activeInHierarchy) return;
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            bool navigating =
                (keyboard != null && (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame
                    || keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame
                    || keyboard.tabKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                || (gamepad != null && (gamepad.dpad.up.wasPressedThisFrame || gamepad.dpad.down.wasPressedThisFrame
                    || gamepad.buttonSouth.wasPressedThisFrame || gamepad.leftStick.ReadValue().sqrMagnitude > 0.25f));
            if (navigating) events.SetSelectedGameObject(first);
        }
    }
}
