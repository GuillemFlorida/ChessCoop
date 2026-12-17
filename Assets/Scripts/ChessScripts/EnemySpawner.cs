using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class EnemySpawner : NetworkBehaviour
{
    public List<NetworkObject> listaPrefabsEnemigos;
    public LayerMask capaGround;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        EventManager.onbuttonpressed += PedirSpawn;
    }

    public override void OnNetworkDespawn()
    {
        EventManager.onbuttonpressed -= PedirSpawn;
    }

    public void PedirSpawn()
    {
        Ray rayo = Camera.main.ScreenPointToRay(
            Input.mousePosition);

        if (Physics.Raycast(rayo, out RaycastHit golpe,
            1000f, capaGround))
        {
            SpawnEnServidorRpc(0, golpe.point);
        }
    }

    [Rpc(SendTo.Server)]
    void SpawnEnServidorRpc(int indice, Vector3 posicion,
        RpcParams rpcParams = default)
    {
        ulong id = rpcParams.Receive.SenderClientId;

        if (!PhaseManager.instance.PuedeColocar(id))
            return;

        if (indice < 0 || indice >= listaPrefabsEnemigos.Count)
            return;

        DatosJugador datos = GetComponent<DatosJugador>();

        if (PhaseManager.instance.DentroDeLaPlaca(posicion))
        {
            datos.MensajeRpc("Solo puedes colocar fuera de la placa azul");
            return;
        }

        NetworkObject prefabElegido = listaPrefabsEnemigos[indice];
        EnemyBehaviour datosTropa = prefabElegido.GetComponent<EnemyBehaviour>();

        // Las tropas van a por el rival
        ulong playerid = id;

        foreach (var player in NetworkManager.Singleton.ConnectedClients)
        {
            if (player.Key != id)
            {
                playerid = player.Key;
                break;
            }
        }

        if (playerid == id)
        {
            datos.MensajeRpc("No hay rival en la partida");
            return;
        }

        if (!datos.GastarOro((int)datosTropa.cost))
        {
            datos.MensajeRpc("No tienes oro suficiente");
            return;
        }

        NetworkObject enemigoInstanciado = Instantiate(
            prefabElegido, posicion, Quaternion.identity);

        EnemyBehaviour tropa = enemigoInstanciado.GetComponent<EnemyBehaviour>();
        tropa.targetPlayerId = playerid;
        tropa.quienLaColoca = id;
        tropa.equipoDelQueLaColoca = datos.equipo.Value;

        Transform pies = enemigoInstanciado.transform.Find("Pies");

        enemigoInstanciado.transform.position +=
            posicion - pies.position;

        enemigoInstanciado.Spawn(false);

        datos.estadisticas.tropasColocadas++;
        datos.EventoRpc("tropaColocada", PhaseManager.instance.ronda.Value, datos.oro.Value);
    }
}
