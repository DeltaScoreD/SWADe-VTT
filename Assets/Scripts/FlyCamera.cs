using Swade;
using UnityEngine;
using UnityEngine.InputSystem;

// Стартовая позиция и наклон берутся из Transform камеры в Game.
[RequireComponent(typeof(Camera))]
public sealed class FlyCamera : MonoBehaviour
{
    [Header("Ввод")]
    [SerializeField] private Desk interfaceController;
    [SerializeField] private BoardInput boardInput;

    [Header("Движение")]
    [SerializeField, Range(2,60)] private float moveSpeed = 10;
    [SerializeField, Min(0)] private float verticalSpeed = 8;
    [SerializeField, Min(0)] private float zoomSpeed = .02f;
    [SerializeField, Min(0)] private float rotateSpeed = .2f;
    [SerializeField, Min(.1f)] private float smoothing = 10;

    [Header("Границы")]
    [SerializeField, Min(.1f)] private float minHeight = 1;
    [SerializeField, Min(1)] private float maxHeight = 40;
    [SerializeField, Min(1)] private float boundsHalfSize = 30;
    [SerializeField, Tooltip("Расширять пределы для крупных карт, сохраняя заданные значения в Inspector.")]
    private bool expandForLargeBoards = true;

    [Header("Фокус на объекте")]
    [SerializeField, Range(10,89)] private float focusPitch = 55;
    [SerializeField, Min(1)] private float focusDistance = 9;

    private Vector3 startPosition;
    private Vector3 startAngles;
    private Vector3 destination;
    private float pitch;
    private float yaw;
    private float boardSize;

    public float Speed
    {
        get => moveSpeed;
        set => moveSpeed = Mathf.Clamp(value, 2, 60);
    }

    private void Awake()
    {
        startPosition = transform.position;
        startAngles = transform.eulerAngles;
        Center();
    }

    public void Center()
    {
        destination = startPosition;
        yaw = startAngles.y;
        pitch = startAngles.x;
    }

    public void Frame(Vector3 point)
    {
        pitch = focusPitch;
        destination = point - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * focusDistance;
    }

    public void Bounds(float size) => boardSize = size;

    public void TopDown()
    {
        pitch = 89;
        yaw = 0;
        destination = new Vector3(0, Mathf.Min(maxHeight, 24), -.4f);
    }

    private void LateUpdate()
    {
        if (interfaceController.Typing() || boardInput.CapturesPointer)
        {
            destination = transform.position;
            return;
        }

        if (Keyboard.current != null)
            Move(Keyboard.current);
        if (Mouse.current != null && !interfaceController.Over())
            OrbitAndZoom(Mouse.current);

        float extent = boundsHalfSize;
        float ceiling = maxHeight;
        if (expandForLargeBoards)
        {
            extent = Mathf.Max(extent, boardSize * .65f);
            ceiling = Mathf.Max(ceiling, boardSize * 1.5f);
        }
        destination.x = Mathf.Clamp(destination.x, -extent, extent);
        destination.z = Mathf.Clamp(destination.z, -extent, extent);
        destination.y = Mathf.Clamp(destination.y, minHeight, Mathf.Max(ceiling, minHeight));

        float blend = 1 - Mathf.Exp(-smoothing * Time.deltaTime);
        Vector3 position = Vector3.Lerp(transform.position, destination, blend);
        transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0));
    }

    private void Move(Keyboard keyboard)
    {
        Vector3 direction = Vector3.zero;
        if (keyboard.wKey.isPressed) direction += Vector3.forward;
        if (keyboard.sKey.isPressed) direction += Vector3.back;
        if (keyboard.aKey.isPressed) direction += Vector3.left;
        if (keyboard.dKey.isPressed) direction += Vector3.right;

        Vector3 horizontal = Quaternion.Euler(0, yaw, 0) * direction.normalized;
        destination += horizontal * (moveSpeed * Time.deltaTime);
        if (keyboard.leftShiftKey.isPressed) destination.y += verticalSpeed * Time.deltaTime;
        if (keyboard.cKey.isPressed) destination.y -= verticalSpeed * Time.deltaTime;
    }

    private void OrbitAndZoom(Mouse mouse)
    {
        if (mouse.middleButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            yaw += delta.x * rotateSpeed;
            pitch = Mathf.Clamp(pitch - delta.y * rotateSpeed, 10, 89);
        }
        // В разных режимах Input System один шаг колеса даёт 1 или 120 единиц.
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) <= 1) scroll *= 120;
        float distance = Mathf.Clamp(scroll * zoomSpeed, -6, 6);
        destination += Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * distance;
    }
}
