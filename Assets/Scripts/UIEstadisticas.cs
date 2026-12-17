using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Boton de estadisticas del Lobby: carga el perfil de Unity Cloud y lo muestra
public class UIEstadisticas : MonoBehaviour
{
    public Button botonEstadisticas;
    public Button botonCerrar;
    public GameObject panelEstadisticas;
    public TMP_Text textoEstadisticas;

    void OnEnable()
    {
        botonEstadisticas.onClick.AddListener(Abrir);
        botonCerrar.onClick.AddListener(Cerrar);
    }

    void OnDisable()
    {
        botonEstadisticas.onClick.RemoveAllListeners();
        botonCerrar.onClick.RemoveAllListeners();
    }

    async void Abrir()
    {
        panelEstadisticas.SetActive(true);
        textoEstadisticas.text = "Cargando...";

        try
        {
            await EstadisticasManager.instance.Iniciar();
            await EstadisticasManager.instance.CargarPerfil();
        }
        catch (System.Exception e)
        {
            textoEstadisticas.text = "No se han podido cargar las estadisticas\n" + e.Message;
            return;
        }

        PerfilJugador p = EstadisticasManager.instance.perfil;
        int porcentaje = p.partidasJugadas > 0 ? p.victorias * 100 / p.partidasJugadas : 0;

        textoEstadisticas.text =
            "Partidas jugadas: " + p.partidasJugadas + "\n" +
            "Victorias: " + p.victorias + "\n" +
            "Derrotas: " + p.derrotas + "\n" +
            "Porcentaje de victorias: " + porcentaje + "%\n" +
            "Enemigos eliminados: " + p.enemigosEliminados + "\n" +
            "Tropas colocadas: " + p.tropasColocadas + "\n" +
            "Oro ganado: " + p.oroGanado + "\n" +
            "Mejor ronda: " + p.mejorRonda + "\n" +
            "Tiempo jugado: " + p.segundosJugados / 60 + " min";
    }

    void Cerrar()
    {
        panelEstadisticas.SetActive(false);
    }
}
