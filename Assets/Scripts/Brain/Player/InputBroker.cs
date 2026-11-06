using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(InputHandler))]
public class InputBroker : MonoBehaviour
{
    LocomotionController locomotionController;
    GameObject player;
    public CameraController camController;
    OrientationController orientationController;

    JumpComponent jumpComponent;
    MeleeAttackComponent meleeAttackComponent;
    Vector2 mousePos;
    InputHandler input;
    Vector3 moveDir;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = this.gameObject;
        camController = player.GetComponent<CameraController>();
        input = player.GetComponent<InputHandler>();
        locomotionController = player.GetComponent<LocomotionController>();
        jumpComponent = player.GetComponent<JumpComponent>();
        meleeAttackComponent = player.GetComponent<MeleeAttackComponent>();
        orientationController = player.GetComponent<OrientationController>();
    }

    // Update is called once per frame
    void Update()
    {
        mousePos = input.getMousePos();
        Vector2 movementInput = input.getMovementInput();
        moveDir = orientationController.getRight() * movementInput.x + orientationController.getForward() * movementInput.y;
        orientationController.setMovementDirection(moveDir);
        locomotionController.setMoveDir(moveDir);

        if (InputSystem.actions["Player/Jump"].WasPressedThisFrame())
        {
            jumpComponent?.RequestJump();
        }
        if (Input.GetKeyDown(KeyCode.E))
        {
            camController?.nextCamera();
        }
        if (InputSystem.actions["Player/Attack"].WasPressedThisFrame())
        {
            meleeAttackComponent?.RequestAttack();
        }
    }

    public Vector2 getMousePos()
    {
        return mousePos;
    }
}
