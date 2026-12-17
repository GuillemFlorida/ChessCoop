using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// UI de texto de la escena FinalGame. Escucha al EventManager.
public class UIPartida : MonoBehaviour
{
    public TMP_Text textoFase;
    public TMP_Text textoRonda;
    public TMP_Text textoOro;
    public TMP_Text textoVida;
    public Slider barraVida;
    public TMP_Text textoCuentaAtras;
    public TMP_Text textoMensaje;
    public GameObject botonListo;
    public TMP_Text textoListo;

    [Header("Final")]
    public GameObject panelFinal;
    public TMP_Text textoResultado;
    public TMP_Text textoEstadisticas;
    public Button botonVolver;

    private int oro;
    private float ocultarMensaje;
    private float ocultarCambioOro;
    private int cambioOro;
    private bool vidaIniciada = false;

    void OnEnable()
    {
        EventManager.onVidaCambiada += VidaCambiada;
        EventManager.onOroCambiado += OroCambiado;
        EventManager.onMensaje += Mensaje;
        EventManager.onPartidaTerminada += PartidaTerminada;
        EventManager.onPartidaCancelada += PartidaCancelada;
        botonVolver.onClick.AddListener(Volver);
        NetworkManager.Singleton.OnClientStopped += Desconectado;
    }

    void OnDisable()
    {
        EventManager.onVidaCambiada -= VidaCambiada;
        EventManager.onOroCambiado -= OroCambiado;
        EventManager.onMensaje -= Mensaje;
        EventManager.onPartidaTerminada -= PartidaTerminada;
        EventManager.onPartidaCancelada -= PartidaCancelada;
        botonVolver.onClick.RemoveAllListeners();

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientStopped -= Desconectado;
    }

    void Update()
    {
        PhaseManager fases = PhaseManager.instance;

        if (fases == null || !fases.IsSpawned)
            return;

        // La primera vez cogemos la vida a mano, luego llega por el EventManager
        if (!vidaIniciada && NetworkManager.Singleton.LocalClient.PlayerObject != null)
        {
            DatosVida datos = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<Health>().datosVida.Value;
            VidaCambiada(datos.vida, datos.vidaMaxima);
            vidaIniciada = true;
        }

        int segundos = Mathf.CeilToInt(fases.TiempoRestante());

        textoRonda.text = "Ronda " + fases.ronda.Value;

        if (fases.fase.Value == Fase.Colocacion)
            textoFase.text = "COLOCACION - " + segundos + "s";
        else if (fases.fase.Value == Fase.Combate)
            textoFase.text = "COMBATE - " + segundos + "s";
        else
            textoFase.text = "";

        textoCuentaAtras.text = fases.fase.Value == Fase.CuentaAtras ? segundos.ToString() : "";

        botonListo.SetActive(fases.fase.Value == Fase.Colocacion);
        textoListo.text = "LISTO (" + fases.numeroListos.Value + "/" + 2 + ")";

        textoOro.text = "Oro: " + oro;
        if (Time.time < ocultarCambioOro)
            textoOro.text += (cambioOro > 0 ? "  +" : "  ") + cambioOro;

        if (Time.time > ocultarMensaje)
            textoMensaje.text = "";
    }

    void VidaCambiada(int vida, int vidaMaxima)
    {
        textoVida.text = "Vida: " + vida + " / " + vidaMaxima;
        barraVida.maxValue = vidaMaxima;
        barraVida.value = vida;
    }

    void OroCambiado(int nuevo, int cambio)
    {
        oro = nuevo;
        cambioOro = cambio;
        ocultarCambioOro = Time.time + 1.5f;
    }

    void Mensaje(string texto)
    {
        textoMensaje.text = texto;
        ocultarMensaje = Time.time + 2f;
    }

    void PartidaTerminada(EstadisticasPartida e)
    {
        panelFinal.SetActive(true);
        textoResultado.text = e.victoria ? "VICTORIA" : "DERROTA";
        textoEstadisticas.text =
            "Rondas: " + e.rondas + "\n" +
            "Duracion: " + e.duracion / 60 + "m " + e.duracion % 60 + "s\n" +
            "Enemigos eliminados: " + e.enemigosEliminados + "\n" +
            "Tropas colocadas: " + e.tropasColocadas + "\n" +
            "Oro ganado: " + e.oroGanado + "\n" +
            "Oro gastado: " + e.oroGastado + "\n" +
            "Dano hecho: " + e.danoHecho + "\n" +
            "Dano recibido: " + e.danoRecibido;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void PartidaCancelada(string motivo)
    {
        panelFinal.SetActive(true);
        textoResultado.text = "PARTIDA CANCELADA";
        textoEstadisticas.text = motivo;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Desconectado(bool eraHost)
    {
        if (panelFinal.activeSelf)
            return;

        panelFinal.SetActive(true);
        textoResultado.text = "DESCONECTADO";
        textoEstadisticas.text = "El rival se ha ido de la partida";
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Cierra la sala y vuelve al Lobby
    void Volver()
    {
        StartCoroutine(VolverAlLobby());
    }

    // Se borra el NetworkManager y se espera un frame antes de cargar el Lobby,
    // si no el NetworkManager nuevo del Lobby choca con el viejo
    IEnumerator VolverAlLobby()
    {
        NetworkManager.Singleton.Shutdown();
        Destroy(NetworkManager.Singleton.gameObject);
        yield return null;
        SceneManager.LoadScene("Lobby");
    }
}
