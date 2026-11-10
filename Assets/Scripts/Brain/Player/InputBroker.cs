using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(InputHandler))]
public class InputBroker : MonoBehaviour
{
    LocomotionController locomotionController;
    GameObject player;
    public CameraController camController;
    OrientationController orientationController;

    WeaponController weapon;
    JumpComponent jumpComponent;
    MeleeAttackComponent meleeAttackComponent;
    RangeComponent RangeAttackComponent;
    Vector2 mousePos;
    InputHandler input;
    Vector3 moveDir;

    public KeyCode changeWeaponKey;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = this.gameObject;
        camController = player.GetComponent<CameraController>();
        input = player.GetComponent<InputHandler>();
        locomotionController = player.GetComponent<LocomotionController>();
        jumpComponent = player.GetComponent<JumpComponent>();
        meleeAttackComponent = player.GetComponent<MeleeAttackComponent>();
        RangeAttackComponent = player.GetComponent<RangeComponent>();
        orientationController = player.GetComponent<OrientationController>();
        weapon = player.GetComponent<WeaponController>();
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
        if(Input.GetKeyDown(changeWeaponKey))
        {
            weapon.nextWeapon();
        }
        if(Input.GetKeyDown(KeyCode.X))
        {
            Time.timeScale = 0.01f;
        }
        if (InputSystem.actions["Player/Attack"].WasPressedThisFrame())
        {
            meleeAttackComponent?.RequestAttack();
            RangeAttackComponent?.tryActivate();

        }
    }

    public Vector2 getMousePos()
    {
        return mousePos;
    }
}
