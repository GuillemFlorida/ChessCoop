using Unity.Netcode;
using UnityEngine;

// Va en el prefab del jugador: oro, equipo y estadisticas de la partida
public class DatosJugador : NetworkBehaviour
{
    public NetworkVariable<int> oro = new NetworkVariable<int>();
    public NetworkVariable<int> equipo = new NetworkVariable<int>(-1);

    public Color colorAliado = new Color(0.25f, 0.5f, 1f);
    public Color colorEnemigo = new Color(1f, 0.25f, 0.25f);

    // Solo se usa en el servidor
    public EstadisticasPartida estadisticas;

    public override void OnNetworkSpawn()
    {
        oro.OnValueChanged += OroCambiado;
        equipo.OnValueChanged += EquipoCambiado;
        EquipoCambiado(-1, equipo.Value);

        foreach (SkinnedMeshRenderer render in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            foreach (Material material in render.materials)
            {
                material.color = IsOwner ? colorAliado : colorEnemigo;
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        oro.OnValueChanged -= OroCambiado;
        equipo.OnValueChanged -= EquipoCambiado;
    }

    void OroCambiado(int anterior, int nuevo)
    {
        if (IsOwner)
        {
            EventManager.onOroCambiado?.Invoke(nuevo, nuevo - anterior);
        }
    }

    void EquipoCambiado(int anterior, int nuevo)
    {
        if (nuevo >= 0)
        {
            gameObject.layer = LayerMask.NameToLayer("Jugador" + (nuevo + 1));
        }
    }

    public void SumarOro(int cantidad)
    {
        oro.Value += cantidad;
        estadisticas.oroGanado += cantidad;
    }

    public bool GastarOro(int cantidad)
    {
        if (oro.Value < cantidad)
            return false;

        oro.Value -= cantidad;
        estadisticas.oroGastado += cantidad;
        return true;
    }

    public void EnemigoEliminado()
    {
        estadisticas.enemigosEliminados++;
        SumarOro(PhaseManager.instance.oroPorBaja);
        EventoRpc("tropaEliminada", PhaseManager.instance.ronda.Value, oro.Value);
    }

    [Rpc(SendTo.Owner)]
    public void MensajeRpc(string texto)
    {
        EventManager.onMensaje?.Invoke(texto);
    }

    [Rpc(SendTo.Owner)]
    public void EventoRpc(string nombre, int ronda, int valor)
    {
        EventManager.onEventoPartida?.Invoke(nombre, ronda, valor);
    }

    [Rpc(SendTo.Owner)]
    public void PartidaTerminadaRpc(EstadisticasPartida resultado)
    {
        EventManager.onPartidaTerminada?.Invoke(resultado);
    }

    // Solo en el servidor: devuelve los datos del jugador con ese id
    public static DatosJugador De(ulong id)
    {
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(id, out NetworkClient cliente) ||
            cliente.PlayerObject == null)
            return null;

        return cliente.PlayerObject.GetComponent<DatosJugador>();
    }
}
