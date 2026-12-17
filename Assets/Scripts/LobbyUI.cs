using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

// Exercise 8: replaces UIButtons in the Lobby. Put it on the LobbyManager GameObject.
public class LobbyUI : MonoBehaviour
{
    [Header("Relay")]
    [SerializeField] private RelayManager relayManager;
    [SerializeField] private string connectionType = "wss";

    [Header("UI")]
    [SerializeField] private GameObject initButtons;
    [SerializeField] private GameObject joinButtons;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button joinPartyButton;
    [SerializeField] private TMP_Text hostCode;
    [SerializeField] private TMP_Text textoEstado;
    [SerializeField] private LobbyManager lobbyManager;

    private bool toggleButtons = false;
    private string codigoSala = "";
    private string mensajeDesconexion = "";

    private void Update()
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            textoEstado.text = mensajeDesconexion;
        else if (lobbyManager.IsSpawned && lobbyManager.TiempoRestante() >= 0)
            textoEstado.text = "La partida empieza en " + Mathf.CeilToInt(lobbyManager.TiempoRestante());
        else if (NetworkManager.Singleton.IsHost)
            textoEstado.text = "Esperando rival...\nCodigo de sala: " + codigoSala;
        else
            textoEstado.text = "Conectado, esperando al host...";
    }

    // Si se pierde la conexion en el Lobby vuelven a salir los botones
    private void ConexionPerdida(bool eraHost)
    {
        mensajeDesconexion = "Se ha perdido la conexion";
        toggleButtons = false;
        initButtons.SetActive(true);
        joinButtons.SetActive(false);
        hostButton.interactable = true;
        clientButton.interactable = true;
    }

    private void OnEnable()
    {
        hostButton.onClick.AddListener(OnStartHostClickAsync);
        joinPartyButton.onClick.AddListener(OnStartClientClickAsync);
        clientButton.onClick.AddListener(ToggleButtons);
        backButton.onClick.AddListener(ToggleButtons);
        NetworkManager.Singleton.OnClientStopped += ConexionPerdida;
    }

    private void OnDisable()
    {
        hostButton.onClick.RemoveAllListeners();
        joinPartyButton.onClick.RemoveAllListeners();
        clientButton.onClick.RemoveAllListeners();
        backButton.onClick.RemoveAllListeners();

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientStopped -= ConexionPerdida;
    }

    public async void OnStartHostClickAsync()
    {
        hostButton.interactable = false;
        initButtons.SetActive(false);
        mensajeDesconexion = "";
        try
        {
            int maxPlayers = NetworkManager.Singleton.GetComponent<ConnectionApprovalHandler>().MaxPlayers;
            codigoSala = await relayManager.StartHostWithRelay(maxPlayers, connectionType);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error starting host with Relay: {e.Message}");
            hostButton.interactable = true;
            initButtons.SetActive(true);
        }
    }

    public async void OnStartClientClickAsync()
    {
        clientButton.interactable = false;
        joinButtons.SetActive(false);
        mensajeDesconexion = "";
        try
        {
            // TMP input text ends with a zero-width space (​), remove it
            string code = hostCode.text.Trim().Replace("​", "");
            Debug.Log($"Joining with code '{code}' (length {code.Length})");
            await relayManager.StartClientWithRelay(code, connectionType);
        }
        catch (Exception e)
        {
            Debug.LogError($"Error joining with Relay: {e.Message}");
            clientButton.interactable = true;
            joinButtons.SetActive(true);
        }
    }

    public void OnStartServerClick()
    {
        NetworkManager.Singleton.StartServer();
    }

    private void ToggleButtons()
    {
        toggleButtons = !toggleButtons;
        initButtons.SetActive(!toggleButtons);
        joinButtons.SetActive(toggleButtons);
    }
}
