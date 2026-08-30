using TMPro;
using UnityEngine.EventSystems;

public static class UIInputFocusGuard
{
    public static bool IsTextInputFocused
    {
        get
        {
            if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null)
            {
                return false;
            }

            TMP_InputField inputField =
                EventSystem.current.currentSelectedGameObject.GetComponentInParent<TMP_InputField>();
            return inputField != null && inputField.isFocused;
        }
    }
}
