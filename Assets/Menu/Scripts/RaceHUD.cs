using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interface de course : place (1/12) en haut à gauche, carte en bas à gauche,
/// compteur de vitesse en bas à droite.
/// </summary>
public class RaceHUD : MonoBehaviour
{
    [Header("Place")]
    [SerializeField] private Text placeText;

    [Header("Compteur")]
    [SerializeField] private RectTransform needle;
    [SerializeField] private float maxSpeed = 360f;       // vitesse au bout du cadran (km/h)
    [SerializeField] private float zeroAngle = 135f;      // rotation Z de l'aiguille à 0 km/h
    [SerializeField] private float maxAngle = -135f;      // rotation Z de l'aiguille à la vitesse max
    [SerializeField] private float needleSmoothing = 8f;
    [SerializeField] private Rigidbody target;            // voiture suivie (vide = voiture du joueur local)

    [Header("Carte")]
    [SerializeField] private RawImage cardImage;
    [SerializeField] private Texture[] cardFronts;        // cartes 1 à 10 (index 0 = carte 1)
    [SerializeField] private Texture cardBack;

    private float displayedSpeed;

    private void Start() => SetCard(0);

    private void Update()
    {
        // Pas de voiture assignée : on prend celle du joueur local dès qu'elle existe
        if (target == null)
        {
            var nm = NetworkManager.Singleton;
            var player = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
            if (player != null) target = player.GetComponent<Rigidbody>();
        }

        float speed = target != null ? target.linearVelocity.magnitude * 3.6f : 0f;
        displayedSpeed = Mathf.Lerp(displayedSpeed, speed, 1f - Mathf.Exp(-needleSmoothing * Time.deltaTime));
        SetNeedle(displayedSpeed);
    }

    /// <summary>Affiche la place, ex : SetPlace(1, 12) -> "1/12".</summary>
    public void SetPlace(int place, int total)
    {
        if (placeText != null) placeText.text = place + "/" + total;
    }

    /// <summary>Affiche une carte de 1 à 10, ou le dos de la carte avec 0.</summary>
    public void SetCard(int number)
    {
        if (cardImage == null) return;
        bool front = number >= 1 && number <= cardFronts.Length;
        cardImage.texture = front ? cardFronts[number - 1] : cardBack;
    }

    private void SetNeedle(float kmh)
    {
        if (needle == null) return;
        float t = Mathf.Clamp01(kmh / maxSpeed);
        needle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(zeroAngle, maxAngle, t));
    }
}
