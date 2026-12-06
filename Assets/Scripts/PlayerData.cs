using System;
using Unity.Netcode;

public struct PlayerData : INetworkSerializable, IEquatable<PlayerData>
{
    public ulong id;
    public bool ready;
    public int rang;          // slot de départ (ordre de connexion)
    public int targetNum;     // numéro de la carte piochée = place à viser (-1 = pas de carte)
    public int points;        // score (points de "temps en tête", puis score final)
    public bool revealed;     // la carte a été piochée / retournée
    public int place;         // place actuelle en course (1 = premier)
    public int finishPlace;   // place d'arrivée (0 = pas encore arrivé)
    public int laps;          // tours terminés
    public bool isBot;        // voiture pilotée par l'IA (spawnée par l'hôte)
    public bool missed;       // a dépassé son prochain checkpoint sans passer dedans -> ne gagne pas de points
    public bool dnf;          // éliminé : n'a pas passé de checkpoint à temps (AFK)
    public float cpDeadline;  // raceTime avant lequel il doit passer son prochain checkpoint

    public readonly bool Equals(PlayerData other)
    {
        return id == other.id
            && ready == other.ready
            && rang == other.rang
            && targetNum == other.targetNum
            && points == other.points
            && revealed == other.revealed
            && place == other.place
            && finishPlace == other.finishPlace
            && laps == other.laps
            && isBot == other.isBot
            && missed == other.missed
            && dnf == other.dnf
            && cpDeadline == other.cpDeadline;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref ready);
        serializer.SerializeValue(ref rang);
        serializer.SerializeValue(ref targetNum);
        serializer.SerializeValue(ref points);
        serializer.SerializeValue(ref revealed);
        serializer.SerializeValue(ref place);
        serializer.SerializeValue(ref finishPlace);
        serializer.SerializeValue(ref laps);
        serializer.SerializeValue(ref isBot);
        serializer.SerializeValue(ref missed);
        serializer.SerializeValue(ref dnf);
        serializer.SerializeValue(ref cpDeadline);
    }
}
