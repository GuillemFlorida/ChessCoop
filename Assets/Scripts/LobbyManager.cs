using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class LobbyManager : NetworkBehaviour
{
    private const string GameSceneName = "FinalGame";

    public float tiempoCuentaAtras = 10f;
    public int jugadoresNecesarios = 2;

    // Momento (en el reloj de red) en el que acaba la cuenta atras. -1 = esperando al rival.
    // El servidor lo manda UNA vez y cada pantalla calcula cuanto falta con el mismo reloj,
    // asi los dos ven el mismo numero.
    public NetworkVariable<double> finCuentaAtras = new NetworkVariable<double>(-1);

    private bool cargando = false;

    void Update()
    {
        if (!IsSpawned || !IsServer || cargando)
            return;

        if (NetworkManager.ConnectedClients.Count < jugadoresNecesarios)
        {
            if (finCuentaAtras.Value >= 0)
                finCuentaAtras.Value = -1;
            return;
        }

        if (finCuentaAtras.Value < 0)
            finCuentaAtras.Value = NetworkManager.ServerTime.Time + tiempoCuentaAtras;

        if (TiempoRestante() <= 0)
        {
            cargando = true;
            StartGame();
        }
    }

    // Segundos que faltan, igual en el host y en el cliente. -1 = esperando al rival
    public float TiempoRestante()
    {
        if (finCuentaAtras.Value < 0)
            return -1f;

        return Mathf.Max(0f, (float)(finCuentaAtras.Value - NetworkManager.ServerTime.Time));
    }

    // Starts the main game but only works for the host
    public void StartGame()
    {

        if (!NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("Only the host/server can initiate the game.");
            return;
        }

        // Syncronize all clients.
        SceneEventProgressStatus status = NetworkManager.Singleton.SceneManager.LoadScene(
            GameSceneName,
            LoadSceneMode.Single
        );

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"Error trying to load the scene: {status}");
            cargando = false;
        }
    }
}
