using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SceneWalkController : MonoBehaviour
{
    public Camera viewCamera;
    public float walkSpeed = 8f;
    public float runSpeed = 15f;
    public float lookSensitivity = 2f;
    private CharacterController controller;
    private float pitch = 3f;
    private float verticalSpeed;
    private bool locked = true;
    private bool showHelp = true;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.minMoveDistance = 0f;
        viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        SetCursor(true);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) SetCursor(!locked);
        if (Input.GetKeyDown(KeyCode.H)) showHelp = !showHelp;
        if (Input.GetMouseButtonDown(0) && !locked) SetCursor(true);
        if (locked)
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * lookSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSensitivity, -85f, 85f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 move = transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical");
        move = Vector3.ClampMagnitude(move, 1f) * (Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed);
        if (controller.isGrounded)
        {
            verticalSpeed = -2f;
            if (Input.GetKeyDown(KeyCode.Space)) verticalSpeed = 7f;
        }
        else verticalSpeed += Physics.gravity.y * Time.deltaTime;
        move.y = verticalSpeed;
        controller.Move(move * Time.deltaTime);
    }

    private void SetCursor(bool value)
    {
        locked = value;
        Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !value;
    }

    private void OnGUI()
    {
        if (!showHelp) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
        style.normal.textColor = new Color(.94f,.94f,.88f,.9f);
        GUI.Label(new Rect(24,Screen.height-42,800,30),"FUJI   /   WASD move   ·   Mouse look   ·   Shift run   ·   Space jump   ·   Esc cursor   ·   H hide",style);
    }
}
