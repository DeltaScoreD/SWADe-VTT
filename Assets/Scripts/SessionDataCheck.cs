using UnityEngine;
using UnityEngine.Serialization;
using Swade;


public class SessionDataCheck : MonoBehaviour
{
    [Header("Комната и поле")]
    [SerializeField, FormerlySerializedAs("view")] private Camera mainCamera;
    [SerializeField, FormerlySerializedAs("catalog")] private ModelCatalog modelCatalog;
    [SerializeField, FormerlySerializedAs("desk")] private Desk interfaceController;
    [SerializeField, FormerlySerializedAs("navigation")] private FlyCamera cameraController;

    [SerializeField, Range(.5f, 2f), Tooltip("Размер клетки нового стола в единицах Unity")]
    private float cellSize = 1;

    public Camera view => mainCamera;
    public ModelCatalog catalog => modelCatalog;
    public Desk desk => interfaceController;
    public FlyCamera navigation => cameraController;

    public Room Room
    {
        get; private set;
    }
    private bool previousRunInBackground;

    private void Start()
    {
        previousRunInBackground = Application.runInBackground;
        Application.runInBackground = true;
        var files = new Campaigns(Application.persistentDataPath);
        Room = new Room(files, (kind, key) => catalog.Find(kind, key) != null);
        string secret = PlayerPrefs.GetString("swade.identity", "");
        if (secret.Length != 32)
        {
            secret = System.Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString("swade.identity", secret);
            PlayerPrefs.Save();
        }
        Room.State.board.cellSize = cellSize;
        Room.Start(SessionData.IsHost, SessionData.PlayerName, SessionData.Ip, SessionData.Port, secret);
        desk.Connect(this);
    }

    private void Update()
    {
        Room?.Pump();
        if (desk)
            desk.Tick();
    }

    private void OnDestroy()
    {
        if (desk)
            desk.Disconnect();
        Room?.Dispose();
        Application.runInBackground = previousRunInBackground;
    }
}
