using UnityEngine;
using UnityEngine.InputSystem;

public class OrbitCamera : MonoBehaviour
{
    [SerializeField] float yaw = 20f, pitch = 52f, distance = 17f;
    [SerializeField] Vector3 focus = Vector3.zero;
    [SerializeField] float panSpeed = 10f;
    [SerializeField] float rotateSpeed = 0.2f;
    [SerializeField] float zoomSpeed = 0.01f;
    [SerializeField] float minDistance = 5f, maxDistance = 32f;
    [SerializeField] float boundsHalfSize = 12f;   // насколько далеко от центра можно уехать

    float targetYaw, targetPitch, targetDistance;
    Vector3 targetFocus;

    void Start()
    {
        targetYaw = yaw; targetPitch = pitch; targetDistance = distance; targetFocus = focus;
        Apply(1f);
		Debug.Log("Start: focus=" + focus + " distance=" + distance + " pos=" + transform.position);
    }

    void Update()
    {
		if (Time.frameCount < 5) Debug.Log("Update " + Time.frameCount + ": focus=" + focus + " pos=" + transform.position);
        var mouse = Mouse.current;
        var kb = Keyboard.current;
        if (mouse == null || kb == null) return;

        // вращение: удерживаем правую кнопку мыши
        if (mouse.middleButton.isPressed)
        {
            Vector2 d = mouse.delta.ReadValue();
            targetYaw += d.x * rotateSpeed;
            targetPitch = Mathf.Clamp(targetPitch - d.y * rotateSpeed, 20f, 85f);
        }

        // приближение колесом
        float scroll = mouse.scroll.ReadValue().y;
        targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed, minDistance, maxDistance);

        // сдвиг WASD относительно текущего поворота
        float mx = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float mz = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        if (mx != 0f || mz != 0f)
        {
            Vector3 move = Quaternion.Euler(0f, targetYaw, 0f) * new Vector3(mx, 0f, mz);
            targetFocus += move * panSpeed * Time.deltaTime;
            targetFocus.x = Mathf.Clamp(targetFocus.x, -boundsHalfSize, boundsHalfSize);
            targetFocus.z = Mathf.Clamp(targetFocus.z, -boundsHalfSize, boundsHalfSize);
        }

        Apply(1f - Mathf.Exp(-10f * Time.deltaTime));   // плавное приближение к цели
    }

    void Apply(float k)
    {
        yaw = Mathf.LerpAngle(yaw, targetYaw, k);
        pitch = Mathf.Lerp(pitch, targetPitch, k);
        distance = Mathf.Lerp(distance, targetDistance, k);
        focus = Vector3.Lerp(focus, targetFocus, k);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = focus + rot * new Vector3(0f, 0f, -distance);
        transform.LookAt(focus);
    }
}