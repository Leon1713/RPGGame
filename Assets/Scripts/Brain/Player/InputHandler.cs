using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour
{
    public float mouseSensitivity = 1f;
    public bool getInputThisFrame(KeyCode key)
    {
        return Input.GetKeyDown(key);
    }
    public Vector2 getMousePos()
    {
        return Input.mousePosition;
    }
    public bool getInputHeld(KeyCode key)
    {
        return Input.GetKey(key);
    }

    public bool getInputUp(KeyCode key)
    {
        return Input.GetKeyUp(key);
    }

    public Vector2 getMovementInput()
    {
        return InputSystem.actions["Player/Move"].ReadValue<Vector2>();
    }

    public Vector2 getMouseDelta()
    {
        return InputSystem.actions["Player/Look"].ReadValue<Vector2>() * mouseSensitivity;
    }

    public bool getMouseButtonThisFrame(int mouseButton)
    {
        return Input.GetMouseButtonDown(mouseButton);
    }

    public bool getMouseButtonHeld(int mouseButton)
    {
        return Input.GetMouseButton(mouseButton);
    }

    public bool getMouseButtonUp(int mouseButton)
    {
        return Input.GetMouseButtonUp(mouseButton);
    }
}
