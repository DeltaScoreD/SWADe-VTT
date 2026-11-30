using UnityEngine;

public class SessionCheck : MonoBehaviour
{
    void Start()
    {
        Debug.Log("Игрок: " + SessionData.PlayerName + ", хост: " + SessionData.IsHost +
                  ", адрес: " + SessionData.Ip + ":" + SessionData.Port);
    }
}