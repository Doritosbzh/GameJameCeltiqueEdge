using System;
using Unity.Netcode;

public struct PlayerData : INetworkSerializable, IEquatable<PlayerData>
{
    public ulong id;
    public bool ready;
    public int rang;
    public int targetNum;
    public int score;
    public int raceFinished;

    public readonly bool Equals(PlayerData other)
    {
        return id == other.id
            && ready == other.ready
            && rang == other.rang
            && targetNum == other.targetNum
            && score == other.score;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref ready);
        serializer.SerializeValue(ref rang);
        serializer.SerializeValue(ref targetNum);
        serializer.SerializeValue(ref score);
    }
}
