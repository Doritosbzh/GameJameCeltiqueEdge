using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class CircuitManager : MonoBehaviour
{
    [SerializeField] private List<Transform> spawns = new();
    [SerializeField] private NetworkObject carPrefab; // voiture du joueur, spawnée par chaque pair dans cette scène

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
                // Pas de voiture avant cette scène : chaque pair spawn la sienne (il en est propriétaire)
                if (NetworkManager.Singleton.LocalClient.PlayerObject == null)
                    Instantiate(carPrefab).SpawnAsPlayerObject(NetworkManager.Singleton.LocalClientId, true);

                Debug.Log($"Player ('{NetworkManager.Singleton.LocalClient.PlayerObject.name}':{NetworkManager.Singleton.LocalClientId}) spawned at spawn point {GameManager.instance.players[i].rang}");
                NetworkManager.Singleton.LocalClient.PlayerObject.transform.position = spawns[GameManager.instance.players[i].rang - 1].transform.position;
                break;
            }

        }
    }
}
