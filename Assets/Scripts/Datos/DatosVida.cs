using Unity.Netcode;

// Dato serializable propio: Netcode no sabe enviar este struct solo,
// asi que le decimos que campos mete en el paquete y en que orden.
public struct DatosVida : INetworkSerializable
{
    public int vida;
    public int vidaMaxima;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref vida);
        serializer.SerializeValue(ref vidaMaxima);
    }
}
