using System.Net;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class NetworkConnection : MonoBehaviour
{
    [SerializeField] private InputField ipTextField;
    private const ushort port = 7777;

    public void Host()
    {
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");

        if (NetworkManager.Singleton.StartHost())
            NetworkManager.Singleton.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);
        else
            Debug.LogError("Can't host");
    }

    public void Join()
    {
        string ip = ipTextField.text.Trim();

        if (!IPAddress.TryParse(ip, out _))
        {
            Debug.LogWarning("Ip invalide : " + ip);
            return;
        }

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetConnectionData(ip, port);

        if (!NetworkManager.Singleton.StartClient())
            Debug.LogError("Can't start the client");
    }
}
