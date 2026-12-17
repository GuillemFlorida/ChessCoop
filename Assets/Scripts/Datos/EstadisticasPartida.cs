using System;
using Unity.Netcode;

// Se envia por red al acabar la partida (INetworkSerializable)
// y se guarda en Cloud Save como "ultimaPartida" ([Serializable] -> JSON)
[Serializable]
public struct EstadisticasPartida : INetworkSerializable
{
    public bool victoria;
    public int rondas;
    public int duracion;
    public int enemigosEliminados;
    public int tropasColocadas;
    public int oroGanado;
    public int oroGastado;
    public int danoHecho;
    public int danoRecibido;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref victoria);
        serializer.SerializeValue(ref rondas);
        serializer.SerializeValue(ref duracion);
        serializer.SerializeValue(ref enemigosEliminados);
        serializer.SerializeValue(ref tropasColocadas);
        serializer.SerializeValue(ref oroGanado);
        serializer.SerializeValue(ref oroGastado);
        serializer.SerializeValue(ref danoHecho);
        serializer.SerializeValue(ref danoRecibido);
    }
}
