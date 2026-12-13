using UnityEngine;
using TMPro;
using Swade;


public class SessionDataCheck : MonoBehaviour
{
    public Camera view;
    public Light sun;
    public Renderer board;
    public Transform[] frame;
    public ModelCatalog catalog;
    public Shader transparent, lit;
    public Desk desk;
    public MeshFilter grid;
    public LineRenderer ruler;
    public Dice3D dice;
    public GameObject mapPrefab, notePrefab, linePrefab;
    public LineRenderer selectionPrefab, trailPrefab;
    public TMP_Text labelPrefab;
    public Transform pieces;
    public FlyCamera navigation;

    public Room Room
    {
        get; private set;
    }
    bool prior;
    void Start()
    {
        prior = Application.runInBackground;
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
        Room.Start(SessionData.IsHost, SessionData.PlayerName, SessionData.Ip, SessionData.Port, secret);
        desk.Connect(this);
    }
    void Update()
    {
        Room?.Pump();
        if (desk)
            desk.Tick();
    }
    void OnDestroy()
    {
        if (desk)
            desk.Disconnect();
        Room?.Dispose();
        Application.runInBackground = prior;
    }
}
