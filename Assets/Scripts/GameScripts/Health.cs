using UnityEngine;
using Unity.Netcode;

public class Health : NetworkBehaviour
{
    public int vida = 100;   // vida maxima, se cambia en el inspector

    public NetworkVariable<DatosVida> datosVida = new NetworkVariable<DatosVida>();

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            Reiniciar();
        }

        datosVida.OnValueChanged += VidaCambiada;
        VidaCambiada(datosVida.Value, datosVida.Value);
    }

    public override void OnNetworkDespawn()
    {
        datosVida.OnValueChanged -= VidaCambiada;
    }

    void VidaCambiada(DatosVida anterior, DatosVida nueva)
    {
        if (IsLocalPlayer)
        {
            EventManager.onVidaCambiada?.Invoke(nueva.vida, nueva.vidaMaxima);
        }
    }

    public void Reiniciar()
    {
        datosVida.Value = new DatosVida { vida = vida, vidaMaxima = vida };
    }

    public void Curar(int cantidad)
    {
        DatosVida datos = datosVida.Value;
        datos.vida = Mathf.Min(datos.vida + cantidad, datos.vidaMaxima);
        datosVida.Value = datos;
    }

    // Solo en el servidor. atacante = el jugador que ha hecho el dano
    public void QuitarVida(int damage, ulong atacante)
    {
        if (!IsServer || datosVida.Value.vida <= 0)
            return;

        DatosVida datos = datosVida.Value;
        int danoReal = Mathf.Min(damage, datos.vida);   // no contar mas dano que la vida que quedaba
        datos.vida -= danoReal;
        datosVida.Value = datos;

        Debug.Log("Has hecho dano a " + gameObject.name + ", le quedan " + datos.vida + " de vida");

        DatosJugador datosAtacante = DatosJugador.De(atacante);
        if (datosAtacante != null)
            datosAtacante.estadisticas.danoHecho += danoReal;

        if (NetworkObject.IsPlayerObject)
            GetComponent<DatosJugador>().estadisticas.danoRecibido += danoReal;

        if (datos.vida <= 0)
        {
            Morir(datosAtacante);
        }
    }

    void Morir(DatosJugador asesino)
    {
        Debug.Log(gameObject.name + " ha muerto");

        // El jugador no se borra: avisa al PhaseManager y se acaba la partida
        if (NetworkObject.IsPlayerObject)
        {
            PhaseManager.instance.JugadorMuerto(OwnerClientId);
            return;
        }

        if (asesino != null && GetComponent<EnemyBehaviour>() != null)
        {
            asesino.EnemigoEliminado();
        }

        NetworkObject networkObject = GetComponent<NetworkObject>();
        if (networkObject.IsSpawned)
        {
            networkObject.Despawn(true);
        }
    }
}
