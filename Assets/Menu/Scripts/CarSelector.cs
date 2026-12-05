using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// A mettre sur l'objet "voitures". Fait défiler les voitures du menu.
public class CarSelector : MonoBehaviour
{
    [Header("Voitures (glisser les prefabs ici)")]
    [SerializeField] private GameObject[] carPrefabs;

    [Header("Placement de secours (utilisé si aucune voiture n'est posée dans \"voitures\")")]
    [SerializeField] private Vector3 carLocalPosition = new Vector3(2f, 0f, 2f);
    [SerializeField] private float carYaw = 130f;
    [SerializeField] private float spinSpeed = 25f; // > 0 pour faire tourner la voiture

    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    /// <summary>Voiture choisie dans le menu (survit aux changements de scène). Lue par Player.</summary>
    public static int SelectedIndex { get; private set; }

    public int CurrentIndex { get; private set; }
    public GameObject CurrentCar { get; private set; }

    private void Start()
    {
        // La voiture posée à la main dans la scène sert de placeholder :
        // on reprend sa position/rotation pour toutes les voitures suivantes.
        spawnPosition = carLocalPosition;
        spawnRotation = Quaternion.Euler(0f, carYaw, 0f);
        if (transform.childCount > 0)
        {
            var placeholder = transform.GetChild(0);
            spawnPosition = placeholder.localPosition;
            spawnRotation = placeholder.localRotation;
        }
        foreach (Transform child in transform) Destroy(child.gameObject);
        if (carPrefabs != null && carPrefabs.Length > 0) Show(0);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && !IsTyping())
        {
            if (kb.rightArrowKey.wasPressedThisFrame) Next();
            if (kb.leftArrowKey.wasPressedThisFrame) Previous();
        }
        if (CurrentCar != null && spinSpeed != 0f)
            CurrentCar.transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    // A brancher sur les boutons (OnClick). La nouvelle voiture garde l'angle de la précédente.
    public void Next() => ShowKeepingRotation(CurrentIndex + 1);
    public void Previous() => ShowKeepingRotation(CurrentIndex - 1);

    private void ShowKeepingRotation(int index)
    {
        if (CurrentCar == null) { Show(index); return; }
        Quaternion rot = CurrentCar.transform.rotation;   // on copie l'angle avant de détruire l'ancienne voiture
        Show(index);
        if (CurrentCar != null) CurrentCar.transform.rotation = rot;
    }

    // Pas de changement de voiture avec les flèches pendant qu'on écrit dans un champ (ex: l'IP du lobby)
    private static bool IsTyping()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected == null) return false;
        var field = selected.GetComponent<InputField>();
        return field != null && field.isFocused;
    }

    public void Show(int index)
    {
        if (carPrefabs == null || carPrefabs.Length == 0) return;

        CurrentIndex = (index % carPrefabs.Length + carPrefabs.Length) % carPrefabs.Length;
        SelectedIndex = CurrentIndex;
        if (CurrentCar != null) Destroy(CurrentCar);

        CurrentCar = Instantiate(carPrefabs[CurrentIndex], transform);
        CurrentCar.transform.localPosition = spawnPosition;
        CurrentCar.transform.localRotation = spawnRotation;

        var rb = CurrentCar.GetComponentInChildren<Rigidbody>();
        if (rb != null) rb.isKinematic = true; // évite que la voiture tombe
    }
}
