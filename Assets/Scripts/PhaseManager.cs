using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public enum Fase { Esperando, Colocacion, CuentaAtras, Combate, Final }

public class PhaseManager : NetworkBehaviour
{
    public static PhaseManager instance;

    [Header("Tiempos")]
    public float tiempoColocacion = 30f;
    public float tiempoCuentaAtras = 3f;
    public float tiempoMaxCombate = 60f;

    [Header("Economia")]
    public int oroInicial = 100;
    public int oroPorBaja = 10;
    public int oroPorRonda = 30;
    public int oroExtraPorRonda = 15;

    [Header("Vida del jugador")]
    public bool recuperarVidaCadaRonda = true;
    public int vidaRecuperada = 25;

    [Header("Mapa")]
    public Transform[] puntosSpawn;
    public Renderer placaAzul;

    public NetworkVariable<Fase> fase = new NetworkVariable<Fase>(Fase.Esperando);
    // Momento (reloj de red) en el que acaba la fase. Se manda una vez por fase
    // y cada pantalla calcula cuanto falta: los dos ven el mismo tiempo.
    public NetworkVariable<double> finFase = new NetworkVariable<double>();
    public NetworkVariable<int> ronda = new NetworkVariable<int>();
    public NetworkVariable<int> numeroListos = new NetworkVariable<int>();

    public NetworkVariable<bool> faseDisparos =
        new NetworkVariable<bool>(false);

    private const int jugadoresNecesarios = 2;

    private List<ulong> jugadoresListos = new List<ulong>();
    private List<ulong> muertos = new List<ulong>();
    private float inicioPartida;

    private void Awake()
    {
        instance = this;
    }

    public override void OnNetworkSpawn()
    {
        fase.OnValueChanged += FaseCambiada;

        if (IsServer)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted += EscenaCargada;
            NetworkManager.OnClientDisconnectCallback += JugadorDesconectado;
        }
    }

    public override void OnNetworkDespawn()
    {
        fase.OnValueChanged -= FaseCambiada;

        if (IsServer)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted -= EscenaCargada;
            NetworkManager.OnClientDisconnectCallback -= JugadorDesconectado;
        }
    }

    void FaseCambiada(Fase anterior, Fase nueva)
    {
        EventManager.onFaseCambiada?.Invoke(nueva);
    }

    void EscenaCargada(string nombreEscena, LoadSceneMode modo,
        List<ulong> jugadoresCargados, List<ulong> jugadoresNoCargados)
    {
        if (nombreEscena != "FinalGame")
            return;

        // Solo se empieza si los dos jugadores han cargado la escena
        if (jugadoresNoCargados.Count > 0 || NetworkManager.ConnectedClients.Count < jugadoresNecesarios)
        {
            CancelarPartida("El rival no ha podido entrar en la partida");
            return;
        }

        EmpezarPartida();
    }

    void Update()
    {
        if (!IsServer || fase.Value == Fase.Esperando || fase.Value == Fase.Final)
            return;

        if (muertos.Count > 0)
        {
            TerminarPartidaPorMuerte();
            return;
        }

        bool tiempoAcabado = TiempoRestante() <= 0;

        if (fase.Value == Fase.Colocacion && tiempoAcabado)
        {
            EmpezarCuentaAtras();
        }
        else if (fase.Value == Fase.CuentaAtras && tiempoAcabado)
        {
            faseDisparos.Value = true;
            PonerTiempo(tiempoMaxCombate);
            fase.Value = Fase.Combate;
        }
        else if (fase.Value == Fase.Combate &&
                 (tiempoAcabado || FindObjectsByType<EnemyBehaviour>(FindObjectsSortMode.None).Length == 0))
        {
            TerminarRonda();
        }
    }

    void PonerTiempo(float segundos)
    {
        finFase.Value = NetworkManager.ServerTime.Time + segundos;
    }

    // Segundos que quedan de la fase, igual en el host y en el cliente
    public float TiempoRestante()
    {
        return Mathf.Max(0f, (float)(finFase.Value - NetworkManager.ServerTime.Time));
    }

    void EmpezarPartida()
    {
        int equipo = 0;

        foreach (ulong id in NetworkManager.ConnectedClientsIds)
        {
            DatosJugador datos = DatosJugador.De(id);
            datos.equipo.Value = equipo;
            datos.oro.Value = oroInicial;
            datos.estadisticas = new EstadisticasPartida();
            datos.GetComponent<Health>().Reiniciar();
            datos.EventoRpc("partidaIniciada", 1, oroInicial);
            equipo++;
        }

        inicioPartida = Time.time;
        ronda.Value = 1;
        EmpezarColocacion();
    }

    void EmpezarColocacion()
    {
        jugadoresListos.Clear();
        numeroListos.Value = 0;
        faseDisparos.Value = false;
        LlevarJugadoresASuSitio();
        PonerTiempo(tiempoColocacion);
        fase.Value = Fase.Colocacion;
    }

    void EmpezarCuentaAtras()
    {
        LlevarJugadoresASuSitio();
        PonerTiempo(tiempoCuentaAtras);
        fase.Value = Fase.CuentaAtras;
    }

    void TerminarRonda()
    {
        BorrarTropas();

        foreach (ulong id in NetworkManager.ConnectedClientsIds)
        {
            DatosJugador datos = DatosJugador.De(id);
            datos.SumarOro(oroPorRonda + oroExtraPorRonda * ronda.Value);

            if (recuperarVidaCadaRonda)
            {
                datos.GetComponent<Health>().Curar(vidaRecuperada);
            }

            datos.EventoRpc("rondaTerminada", ronda.Value, datos.GetComponent<Health>().datosVida.Value.vida);
        }

        ronda.Value++;
        EmpezarColocacion();
    }

    void LlevarJugadoresASuSitio()
    {
        foreach (ulong id in NetworkManager.ConnectedClientsIds)
        {
            DatosJugador datos = DatosJugador.De(id);
            Transform punto = puntosSpawn[datos.equipo.Value];
            datos.GetComponent<NetcodeDemo.ClientPlayerMove>().IrAPosicionRpc(punto.position, punto.rotation);
        }
    }

    void BorrarTropas()
    {
        foreach (EnemyBehaviour tropa in FindObjectsByType<EnemyBehaviour>(FindObjectsSortMode.None))
        {
            if (tropa.IsSpawned)
            {
                tropa.NetworkObject.Despawn(true);
            }
        }
    }

    // La llama Health cuando un jugador se queda sin vida
    public void JugadorMuerto(ulong id)
    {
        if (!muertos.Contains(id))
        {
            muertos.Add(id);
        }
    }

    void TerminarPartidaPorMuerte()
    {
        ulong perdedor = muertos[0];

        // Si mueren los dos en el mismo frame pierde el que tenga menos oro
        if (muertos.Count > 1 &&
            DatosJugador.De(muertos[1]).oro.Value < DatosJugador.De(muertos[0]).oro.Value)
        {
            perdedor = muertos[1];
        }

        TerminarPartida(perdedor);
    }

    void JugadorDesconectado(ulong id)
    {
        // Si se va mientras carga la escena se cancela; si se va jugando, gana el otro
        if (fase.Value == Fase.Esperando)
            CancelarPartida("El rival se ha desconectado");
        else if (fase.Value != Fase.Final)
            TerminarPartida(id);
    }

    void CancelarPartida(string motivo)
    {
        fase.Value = Fase.Final;
        PartidaCanceladaRpc(motivo);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void PartidaCanceladaRpc(string motivo)
    {
        EventManager.onPartidaCancelada?.Invoke(motivo);
    }

    void TerminarPartida(ulong perdedor)
    {
        faseDisparos.Value = false;
        fase.Value = Fase.Final;
        muertos.Clear();
        BorrarTropas();

        foreach (ulong id in NetworkManager.ConnectedClientsIds)
        {
            DatosJugador datos = DatosJugador.De(id);

            if (datos == null)
                continue;

            datos.estadisticas.victoria = id != perdedor;
            datos.estadisticas.rondas = ronda.Value;
            datos.estadisticas.duracion = (int)(Time.time - inicioPartida);
            datos.PartidaTerminadaRpc(datos.estadisticas);
        }
    }

    public void JugadorListo()
    {
        if (!IsSpawned)
        {
            Debug.LogError("PhaseManager no esta spawneado");
            return;
        }

        JugadorListoRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    void JugadorListoRpc(RpcParams rpcParams = default)
    {
        if (fase.Value != Fase.Colocacion)
            return;

        ulong id = rpcParams.Receive.SenderClientId;

        if (!jugadoresListos.Contains(id))
        {
            jugadoresListos.Add(id);
        }

        numeroListos.Value = jugadoresListos.Count;
        Debug.Log("Jugadores listos: " + jugadoresListos.Count);

        if (jugadoresListos.Count >= jugadoresNecesarios)
        {
            EmpezarCuentaAtras();
        }
    }

    public bool PuedeColocar(ulong id)
    {
        return fase.Value == Fase.Colocacion &&
               !jugadoresListos.Contains(id);
    }

    // Fuera de la placa azul se puede colocar, dentro no
    public bool DentroDeLaPlaca(Vector3 posicion)
    {
        Bounds placa = placaAzul.bounds;
        return posicion.x > placa.min.x && posicion.x < placa.max.x &&
               posicion.z > placa.min.z && posicion.z < placa.max.z;
    }
}
