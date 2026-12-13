using UnityEngine;
using UnityEngine.InputSystem;

public class FlyCamera : MonoBehaviour
{
    [SerializeField] float moveSpeed = 10, verticalSpeed = 8, zoomSpeed = .02f, rotateSpeed = .2f, smoothing = 10;
    [SerializeField] float minHeight = 1, maxHeight = 40, boundsHalfSize = 30;
    public System.Func<bool> Editing, OverUI;
    public bool dragging;
    public float Speed
    {
        get => moveSpeed; set => moveSpeed = Mathf.Clamp(value, 2, 60);
    }
    Vector3 target, home, angles;
    public void Frame(Vector3 point)
    {
        pitch = 55;
        target = point - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * 9;
    }
    float pitch, yaw;
    void Start()
    {
        home = transform.position;
        angles = transform.eulerAngles;
        Center();
        transform.SetPositionAndRotation(home, Quaternion.Euler(angles));
    }
    public void Center()
    {
        target = home;
        yaw = angles.y;
        pitch = angles.x;
    }
    public void Bounds(float size)
    {
        boundsHalfSize = Mathf.Max(30, size * .65f);
        maxHeight = Mathf.Max(40, size * 1.5f);
    }
    public void TopDown()
    {
        pitch = 89;
        yaw = 0;
        target = new Vector3(0, Mathf.Min(maxHeight, 24), -.4f);
    }
    void LateUpdate()
    {
        var m = Mouse.current;
        var k = Keyboard.current;
        if (m == null || k == null || Editing?.Invoke() == true || dragging)
        {
            target = transform.position;
            return;
        }
        var step = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), 0, (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0)).normalized;
        target += Quaternion.Euler(0, yaw, 0) * step * (moveSpeed * Time.deltaTime);
        target.y += ((k.leftShiftKey.isPressed ? 1 : 0) - (k.cKey.isPressed ? 1 : 0)) * verticalSpeed * Time.deltaTime;
        if (OverUI?.Invoke() != true)
        {
            if (m.middleButton.isPressed)
            {
                var delta = m.delta.ReadValue();
                yaw += delta.x * rotateSpeed;
                pitch = Mathf.Clamp(pitch - delta.y * rotateSpeed, 10, 89);
            }
            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) <= 1)
                wheel *= 120;
            target += Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * Mathf.Clamp(wheel * zoomSpeed, -6, 6);
        }
        target.x = Mathf.Clamp(target.x, -boundsHalfSize, boundsHalfSize);
        target.z = Mathf.Clamp(target.z, -boundsHalfSize, boundsHalfSize);
        target.y = Mathf.Clamp(target.y, minHeight, maxHeight);
        transform.SetPositionAndRotation(Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-smoothing * Time.deltaTime)), Quaternion.Euler(pitch, yaw, 0));
    }
}
