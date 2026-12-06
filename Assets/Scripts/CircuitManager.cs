using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class CircuitManager : MonoBehaviour
{
    [SerializeField] private List<Transform> spawns = new();
    [SerializeField] private NetworkObject carPrefab; // voiture du joueur, spawnée par chaque pair dans cette scène

    public static CircuitManager instance;

    public NetworkObject CarPrefab => carPrefab;
    public int SpawnCount => spawns.Count;
    /// <summary>Point de départ pour un slot (rang commence à 1).</summary>
    public Transform GetSpawn(int rang) => spawns.Count == 0 ? transform : spawns[Mathf.Max(0, rang - 1) % spawns.Count];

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
                Transform spawn = spawns[(GameManager.instance.players[i].rang - 1) % spawns.Count];
                NetworkObject po = NetworkManager.Singleton.LocalClient.PlayerObject;
                var rb = po.GetComponent<Rigidbody>();
                if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                po.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
                if (rb != null) { rb.position = spawn.position; rb.rotation = spawn.rotation; }
                break;
            }

        }
    }
}
