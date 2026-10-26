using UnityEngine;

[RequireComponent(typeof(InputHandler))]
public class InputBroker : MonoBehaviour
{
    LocomotionController locomotionController;
    GameObject player;
    public CameraController camController;
    OrientationController orientationController;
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
        orientationController = player.GetComponent<OrientationController>();


    }

    // Update is called once per frame
    void Update()
    {
        mousePos = input.getMousePos();
        moveDir = Vector3.right * input.getMovementInput().x + Vector3.forward * input.getMovementInput().y;
        locomotionController.setMoveDir(moveDir);
    }

    public Vector2 getMousePos()
    {
        return mousePos;
    }
}
