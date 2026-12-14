using UnityEngine;

// Один экземпляр готового prefab. Результат задаёт ведущий, PhysX отвечает за движение.
[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public class DicePhysics : MonoBehaviour
{
    [Header("На этом же объекте")]
    [SerializeField] private Rigidbody body;
    [SerializeField] private AudioSource impactSource;
    [SerializeField] private AudioClip impactSound;

    [Header("Бросок")]
    [Tooltip("Высота центра над дном, когда показываем число. Зависит от формы и масштаба модели.")]
    [SerializeField, Min(0)] private float restingHeight = .33f;
    [SerializeField, Min(0)] private float horizontalSpeed = 2.4f;
    [SerializeField, Min(0)] private float spin = 14;
    [SerializeField, Min(0)] private float minimumImpact = 1.1f;
    [SerializeField, Min(0)] private float impactPause = .12f;

    private Vector3 resultPosition;
    private Quaternion resultRotation;
    private float nextSound;

    public bool Stopped => body.IsSleeping();

    // До броска кость висит в воздухе и не реагирует на физику.
    public void Hold()
    {
        body.isKinematic = true;
    }

    public void Throw(Vector3 position, int sides, int value)
    {
        body.isKinematic = false;
        resultPosition = position + Vector3.up * restingHeight;
        resultRotation = DiceData.FaceUp(sides, value);

        Vector2 direction = Random.insideUnitCircle;
        Vector3 velocity = new Vector3(direction.x, 0, direction.y) * horizontalSpeed;
        body.AddForce(velocity, ForceMode.VelocityChange);
        body.AddTorque(Random.onUnitSphere * spin, ForceMode.VelocityChange);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (body.isKinematic || !impactSource || !impactSound) return;
        if (Time.time < nextSound || collision.relativeVelocity.magnitude < minimumImpact) return;

        impactSource.PlayOneShot(impactSound);
        nextSound = Time.time + impactPause;
    }

    public void ShowResult()
    {
        // Только после остановки раскладываем кости по местам, чтобы числа не перекрывались.
        body.isKinematic = true;
        body.position = resultPosition;
        body.rotation = resultRotation;
    }

    public bool Ready()
    {
        return body && !body.isKinematic && body.useGravity;
    }
}
