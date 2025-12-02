using UnityEngine;

public class RailCameraLook : MonoBehaviour
{
    public float mouseSensitivity = 100f;
    public Vector2 verticalLimits = new Vector2(-60f, 60f); 
    public Vector2 horizontalLimits = new Vector2(-60f, 60f); 

    private float xRotation = 0f;
    private float yRotation = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, verticalLimits.x, verticalLimits.y);

        yRotation += mouseX;
        yRotation = Mathf.Clamp(yRotation, horizontalLimits.x, horizontalLimits.y);

        transform.localRotation = Quaternion.Euler(xRotation, yRotation, 0f);
    }
}