using UnityEngine.EventSystems;
using UnityEngine.UI;

// Unity treats "selected" (keyboard, gamepad) and "under the mouse" separately, so two buttons could light up at once.
// Here the mouse moves the selection instead, and only the selected button lights up.
public class SignButton : Button
{
    private bool pointerInside = false;

    public override void OnPointerEnter(PointerEventData eventData)
    {
        pointerInside = true;
        base.OnPointerEnter(eventData);
        Select();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        pointerInside = false;
        base.OnPointerExit(eventData);
        // no button stays marked once the pointer is gone
        if (EventSystem.current != null) // it is already gone while the scene changes
            EventSystem.current.SetSelectedGameObject(null);
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        // still held down, but the pointer has left the button, so letting go will not click it
        if (state == SelectionState.Pressed && !pointerInside)
            state = SelectionState.Normal;

        // only visible after a key press moved the selection away from under the mouse
        if (state == SelectionState.Highlighted)
            state = SelectionState.Normal;

        base.DoStateTransition(state, instant);
    }
}
