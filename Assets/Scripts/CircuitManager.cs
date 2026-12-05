using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CircuitManager : MonoBehaviour
{
    [SerializeField] private List<Transform> spawns = new();
    private int rang = 0;

    public static CircuitManager instance;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    public void SetSpawn()
    {
        for (int i = 0; i < GameManager.instance.players.Count; i++)
        {
            if (GameManager.instance.players[i].id == NetworkManager.Singleton.LocalClientId)
            {
                Transform car = NetworkManager.Singleton.LocalClient.PlayerObject.transform;
                car.SetPositionAndRotation(spawns[i].position, spawns[i].rotation);
                break;
            }
        }
    }

    public void PlayerFinished(ulong id)
    {
        if (!GameManager.instance.IsServer) return;

        rang++;
        GameManager.instance.PlayerFinished(id, rang);
    }
}
