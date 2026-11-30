using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
    [SerializeField] TMP_InputField nameInput;
    [SerializeField] TMP_InputField ipInput;
    [SerializeField] TMP_InputField portInput;
    [SerializeField] TMP_Text statusText;

    public void OnHostClicked() { Begin(true); }
    public void OnJoinClicked() { Begin(false); }

    void Begin(bool host)
    {
        string playerName = nameInput.text.Trim();
        if (playerName == "") { statusText.text = "Введите имя игрока"; return; }

        int port;
        if (!int.TryParse(portInput.text, out port) || port < 1 || port > 65535)
        { statusText.text = "Порт должен быть числом от 1 до 65535"; return; }

        string ip = ipInput.text.Trim();
        if (!host && ip == "") { statusText.text = "Введите IP-адрес"; return; }

        SessionData.PlayerName = playerName;
        SessionData.Ip = ip == "" ? "127.0.0.1" : ip;
        SessionData.Port = port;
        SessionData.IsHost = host;

        SceneManager.LoadScene("Game");
    }
}