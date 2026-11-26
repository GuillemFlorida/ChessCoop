using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class PhaseManager : NetworkBehaviour
{
    public static PhaseManager instance;

    public NetworkVariable<bool> faseDisparos =
        new NetworkVariable<bool>(false);

    private List<ulong> jugadoresListos = new List<ulong>();

    private bool cambiandoEscena = false;

    public NetworkObject prefabJugadorDisparos;

    private void Awake()
    {
        instance = this;
    }

    public override void OnNetworkSpawn()
    {
        DontDestroyOnLoad(gameObject);

        Debug.Log("PhaseManager spawneado correctamente");

        if (IsServer)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted
                += EscenaCargada;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted
                -= EscenaCargada;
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
        if (faseDisparos.Value || cambiandoEscena)
            return;

        if (NetworkManager.ConnectedClients.Count != 2)
            return;

        ulong id = rpcParams.Receive.SenderClientId;

        if (!jugadoresListos.Contains(id))
        {
            jugadoresListos.Add(id);
        }

        Debug.Log("Jugadores listos: " + jugadoresListos.Count);

        if (jugadoresListos.Count == 2)
        {
            cambiandoEscena = true;

            var estado = NetworkManager.SceneManager.LoadScene(
                "GameTests", LoadSceneMode.Single);

            Debug.Log("Estado de carga: " + estado);

            if (estado != SceneEventProgressStatus.Started)
            {
                cambiandoEscena = false;
                jugadoresListos.Clear();
            }
        }
    }

    public bool PuedeColocar(ulong id)
    {
        return !faseDisparos.Value &&
               !cambiandoEscena &&
               !jugadoresListos.Contains(id);
    }

    void EscenaCargada(
        string nombreEscena,
        LoadSceneMode modo,
        List<ulong> jugadoresCargados,
        List<ulong> jugadoresNoCargados)
    {
        if (nombreEscena != "GameTests" || !cambiandoEscena)
            return;

        if (jugadoresCargados.Count != 2 ||
            jugadoresNoCargados.Count != 0 ||
            NetworkManager.ConnectedClients.Count != 2)
            return;

        List<ulong> ids = new List<ulong>(
            NetworkManager.ConnectedClientsIds);

        int posicion = 0;

        foreach (ulong id in ids)
        {
            NetworkObject jugadorAnterior =
                NetworkManager.ConnectedClients[id].PlayerObject;

            if (jugadorAnterior != null &&
                jugadorAnterior.IsSpawned)
            {
                jugadorAnterior.Despawn(true);
            }

            NetworkObject jugadorNuevo = Instantiate(
                prefabJugadorDisparos,
                new Vector3(posicion, 1, 0),
                Quaternion.identity);

            jugadorNuevo.SpawnAsPlayerObject(id, true);

            posicion += 5;
        }

        faseDisparos.Value = true;
        cambiandoEscena = false;
    }
}