using UnityEngine;
using UnityEngine.InputSystem;

public class FlyCamera : MonoBehaviour
{
    [Header("Скорость")]
    [SerializeField] float moveSpeed = 10f;       // WASD, единиц в секунду
    [SerializeField] float verticalSpeed = 8f;    // Shift / Ctrl
    [SerializeField] float zoomSpeed = 1000000f;     // колесо: единиц на одно деление * 120
    [SerializeField] float rotateSpeed = 0.2f;    // вращение при зажатом колёсике
    [SerializeField] float smoothing = 10f;       // чем больше, тем резче

    [Header("Границы")]
    [SerializeField] float minHeight = 1f;
    [SerializeField] float maxHeight = 40f;
    [SerializeField] float boundsHalfSize = 30f;  // насколько далеко от центра по X и Z

    float yaw, pitch;
    Vector3 targetPosition;

    void Start()
    {
        // стартовая поза берётся из Transform, который вы выставили в редакторе
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
        targetPosition = transform.position;
    }

    void Update()
    {
        var mouse = Mouse.current;
        var kb = Keyboard.current;
        if (mouse == null || kb == null) return;

        // вращение: зажато колёсико
        if (mouse.middleButton.isPressed)
        {
            Vector2 d = mouse.delta.ReadValue();
            yaw += d.x * rotateSpeed;
            pitch = Mathf.Clamp(pitch - d.y * rotateSpeed, 10f, 89f);
        }

        // WASD: только по плоскости XZ, направление берём из поворота камеры вокруг Y
        float mx = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float mz = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        Vector3 planar = Quaternion.Euler(0f, yaw, 0f) * new Vector3(mx, 0f, mz);
        targetPosition += planar * moveSpeed * Time.deltaTime;

        // Shift вверх, Ctrl вниз
        float my = (kb.leftShiftKey.isPressed ? 1f : 0f) - (kb.leftCtrlKey.isPressed ? 1f : 0f);
        targetPosition.y += my * verticalSpeed * Time.deltaTime;

        // колесо: вперёд и назад вдоль взгляда камеры
        float scroll = mouse.scroll.ReadValue().y;
        Vector3 look = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
        targetPosition += look * scroll * zoomSpeed;

        // границы
        targetPosition.x = Mathf.Clamp(targetPosition.x, -boundsHalfSize, boundsHalfSize);
        targetPosition.z = Mathf.Clamp(targetPosition.z, -boundsHalfSize, boundsHalfSize);
        targetPosition.y = Mathf.Clamp(targetPosition.y, minHeight, maxHeight);

        // плавное движение к цели
        float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, k);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}