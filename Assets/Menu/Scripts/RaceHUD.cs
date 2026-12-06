using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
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

    [Header("Fin de course")]
    [Tooltip("Scoreboard de la scène (désactivé au départ, affiché à la fin de la course)")]
    [SerializeField] private Scoreboard scoreboard;

    private float displayedSpeed;
    private bool scoreboardShown;
    private float drawFlip;          // 0 = dos de la carte, 1 = face visible (animation de retournement)
    private GUIStyle big, mid, small;

    private void Start()
    {
        SetCard(0);
        if (scoreboard != null) scoreboard.gameObject.SetActive(false);
    }

    private static GameManager GM => GameManager.instance;

    /// <summary>Données du joueur local dans le GameManager (false si pas en réseau / pas encore inscrit).</summary>
    private bool TryGetLocal(out PlayerData me)
    {
        me = default;
        var gm = GM;
        var nm = NetworkManager.Singleton;
        if (gm == null || !gm.IsSpawned || nm == null || !nm.IsListening) return false;
        for (int i = 0; i < gm.players.Count; i++)
            if (gm.players[i].id == nm.LocalClientId) { me = gm.players[i]; return true; }
        return false;
    }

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

        // --- course : place, carte, pioche, scoreboard ---
        var gm = GM;
        if (TryGetLocal(out PlayerData me))
        {
            if (me.place > 0) SetPlace(me.place, gm.players.Count);
            SetCard(me.revealed && me.targetNum > 0 ? me.targetNum : 0);

            int phase = gm.racePhase.Value;
            drawFlip = Mathf.MoveTowards(drawFlip, me.revealed ? 1f : 0f, Time.deltaTime * 2.5f);

            // pioche : ESPACE / ENTRÉE / bouton A pour retourner sa carte
            if (phase == GameManager.PhaseDraw && !me.revealed && PressedDraw())
                gm.RevealCardRpc();

            if (phase == GameManager.PhaseFinished && !scoreboardShown)
                ShowScoreboard(gm);
        }
    }

    private static bool PressedDraw()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
            || (pad != null && pad.buttonSouth.wasPressedThisFrame);
    }

    private void ShowScoreboard(GameManager gm)
    {
        scoreboardShown = true;
        if (scoreboard == null) return;
        var nm = NetworkManager.Singleton;
        var entries = new List<ScoreEntry>();
        for (int i = 0; i < gm.players.Count; i++)
        {
            PlayerData p = gm.players[i];
            bool local = p.id == nm.LocalClientId;
            entries.Add(new ScoreEntry
            {
                playerName = local ? "You"
                           : p.isBot ? "BOT " + (p.id - GameManager.BotIdBase + 1)
                           : "JOUEUR " + p.rang,
                score = p.points,
                finishedPlace = p.finishPlace,
                rightPosition = !p.dnf && p.finishPlace == p.targetNum,
                isLocalPlayer = local,
            });
        }
        scoreboard.gameObject.SetActive(true);
        scoreboard.Show(entries);
    }

    // ------------------------------------------------------------------------------------
    //  Overlay (IMGUI) : pioche de la carte, décompte, tours et points
    // ------------------------------------------------------------------------------------
    private void OnGUI()
    {
        var gm = GM;
        if (!TryGetLocal(out PlayerData me)) return;
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            mid = new GUIStyle(big);
            small = new GUIStyle(big);
        }
        float W = Screen.width, H = Screen.height, k = H / 1080f;
        big.fontSize = Mathf.RoundToInt(220 * k);
        mid.fontSize = Mathf.RoundToInt(52 * k);
        small.fontSize = Mathf.RoundToInt(34 * k);

        int phase = gm.racePhase.Value;

        if (phase == GameManager.PhaseDraw)
        {
            // grande carte au centre : dos -> retournement -> face
            float cw = 300f * k, ch = 440f * k;
            float scaleX = Mathf.Abs(Mathf.Cos(drawFlip * Mathf.PI));      // effet de rotation
            bool showFront = drawFlip > 0.5f && me.targetNum > 0;
            Texture tex = showFront && me.targetNum <= cardFronts.Length ? cardFronts[me.targetNum - 1] : cardBack;
            if (tex != null)
            {
                float w = Mathf.Max(8f, cw * scaleX);
                GUI.DrawTexture(new Rect(W / 2f - w / 2f, H * 0.5f - ch / 2f, w, ch), tex, ScaleMode.ScaleToFit);
            }
            string msg = !me.revealed ? "Appuie sur ESPACE pour piocher ta carte"
                       : "Tu dois finir  " + me.targetNum + (me.targetNum == 1 ? "er" : "e") + "  !";
            Label(new Rect(0, H * 0.5f + ch / 2f + 10f * k, W, 70f * k), msg, mid);
            int ready = 0;
            for (int i = 0; i < gm.players.Count; i++) if (gm.players[i].revealed) ready++;
            Label(new Rect(0, H * 0.5f + ch / 2f + 80f * k, W, 50f * k), ready + " / " + gm.players.Count + " cartes piochées", small);
        }
        else if (phase == GameManager.PhaseCountdown)
        {
            int c = gm.raceCountdown.Value;
            Label(new Rect(0, H * 0.25f, W, H * 0.35f), c > 0 ? c.ToString() : "GO!", big);
        }
        else if (phase == GameManager.PhaseRacing)
        {
            if (gm.raceTime.Value < 1.5f) Label(new Rect(0, H * 0.25f, W, H * 0.35f), "GO!", big);
            int lap = Mathf.Clamp(me.laps + 1, 1, gm.totalLaps);
            Label(new Rect(0, 20f * k, W, 60f * k), "TOUR " + lap + " / " + gm.totalLaps, mid);
            Label(new Rect(0, 80f * k, W, 50f * k),
                  me.points + " pts   carte : " + (me.targetNum > 0 ? me.targetNum.ToString() : "?"), small);

            if (me.dnf)
            {
                Label(new Rect(0, H * 0.3f, W, 120f * k), "<color=#ff4060>ÉLIMINÉ</color>", mid);
                Label(new Rect(0, H * 0.3f + 90f * k, W, 60f * k), "Aucun checkpoint passé à temps : 0 point", small);
            }
            else if (me.finishPlace == 0)
            {
                // chrono anti-AFK : temps restant pour atteindre le prochain checkpoint
                float left = Mathf.Max(0f, me.cpDeadline - gm.raceTime.Value);
                string col = left < 10f ? "#ff4060" : "#ffffff";
                Label(new Rect(0, 130f * k, W, 50f * k), "<color=" + col + ">CHECKPOINT : " + Mathf.CeilToInt(left) + " s</color>", small);
                if (left < 10f)
                    Label(new Rect(0, H * 0.22f, W, 120f * k), "<color=#ff4060>" + Mathf.CeilToInt(left) + "</color>", mid);

                if (me.missed)
                    Label(new Rect(0, H * 0.32f, W, 70f * k), "<color=#ff4060>CHECKPOINT RATÉ !  Fais demi-tour - pas de points</color>", mid);
            }

            // niveau de drift (relâcher le frein à main = turbo)
            var carCtrl = target != null ? target.GetComponent<PrometeoCarController>() : null;
            if (carCtrl != null && carCtrl.IsDriftActive)
            {
                string[] tiers = { "DRIFT", "DRIFT  ★", "DRIFT  ★★", "DRIFT  ★★★" };
                string[] cols = { "#ffffff", "#5ad1ff", "#ffb020", "#ff50c8" };
                int t = Mathf.Clamp(carCtrl.DriftTier, 0, 3);
                Label(new Rect(0, H * 0.75f, W, 70f * k), "<color=" + cols[t] + ">" + tiers[t] + "</color>", mid);
            }
            else if (carCtrl != null && carCtrl.IsBoosting)
                Label(new Rect(0, H * 0.75f, W, 70f * k), "<color=#ff50c8>TURBO !</color>", mid);
        }
    }

    private static void Label(Rect r, string text, GUIStyle style)
    {
        style.richText = true;
        Color keep = style.normal.textColor;
        // contour noir sur 8 directions : lisible sur n'importe quel fond (ciel, herbe, route)
        style.normal.textColor = Color.black;
        float o = Mathf.Max(2f, style.fontSize * 0.06f);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0)
                    GUI.Label(new Rect(r.x + dx * o, r.y + dy * o, r.width, r.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(r, text, style);
        style.normal.textColor = keep;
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
