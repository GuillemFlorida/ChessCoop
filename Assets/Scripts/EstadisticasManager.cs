using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Analytics;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using UnityEngine;

// Base de datos (Cloud Save) y eventos (Analytics). Esta en el Lobby y no se borra al cambiar de escena.
public class EstadisticasManager : MonoBehaviour
{
    public static EstadisticasManager instance;

    public PerfilJugador perfil = new PerfilJugador();

    private Task tareaIniciar;

    async void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        EventManager.onEventoPartida += RegistrarEvento;
        EventManager.onPartidaTerminada += GuardarPartida;

        try
        {
            await Iniciar();
            await CargarPerfil();
        }
        catch (Exception e)
        {
            Debug.LogError("Error iniciando Unity Services: " + e.Message);
        }
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        EventManager.onEventoPartida -= RegistrarEvento;
        EventManager.onPartidaTerminada -= GuardarPartida;
    }

    // Se llama varias veces (Lobby y Relay) pero solo inicia una vez
    public Task Iniciar()
    {
        if (tareaIniciar == null)
            tareaIniciar = IniciarServicios();

        return tareaIniciar;
    }

    async Task IniciarServicios()
    {
        InitializationOptions opciones = new InitializationOptions();

        // Cada copia del proyecto (Multiplayer Play Mode) usa un perfil distinto,
        // si no los dos jugadores de prueba serian la misma cuenta
        int numero = 0;
        foreach (char letra in Application.dataPath)
            numero = numero * 31 + letra;
        opciones.SetProfile("jugador" + Mathf.Abs(numero % 100000));

        await UnityServices.InitializeAsync(opciones);

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();

        AnalyticsService.Instance.StartDataCollection();
        Debug.Log("Unity Services listo. Jugador: " + AuthenticationService.Instance.PlayerId);
    }

    public async Task CargarPerfil()
    {
        Dictionary<string, Item> datos = await CloudSaveService.Instance.Data.Player.LoadAsync(
            new HashSet<string> { "perfil" });

        if (datos.TryGetValue("perfil", out Item item))
            perfil = item.Value.GetAs<PerfilJugador>();

        Debug.Log("Perfil cargado: " + perfil.partidasJugadas + " partidas");
    }

    async void GuardarPartida(EstadisticasPartida partida)
    {
        perfil.partidasJugadas++;
        if (partida.victoria) perfil.victorias++;
        else perfil.derrotas++;
        perfil.enemigosEliminados += partida.enemigosEliminados;
        perfil.tropasColocadas += partida.tropasColocadas;
        perfil.oroGanado += partida.oroGanado;
        perfil.mejorRonda = Mathf.Max(perfil.mejorRonda, partida.rondas);
        perfil.segundosJugados += partida.duracion;

        CustomEvent evento = new CustomEvent("partidaTerminada");
        evento.Add("victoria", partida.victoria);
        evento.Add("ronda", partida.rondas);
        evento.Add("duracion", partida.duracion);
        evento.Add("enemigosEliminados", partida.enemigosEliminados);
        AnalyticsService.Instance.RecordEvent(evento);

        try
        {
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object>
            {
                { "perfil", perfil },
                { "ultimaPartida", partida }
            });
            Debug.Log("Estadisticas guardadas en Unity Cloud");
        }
        catch (Exception e)
        {
            Debug.LogError("Error guardando en Cloud Save: " + e.Message);
        }
    }

    void RegistrarEvento(string nombre, int ronda, int valor)
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            return;

        CustomEvent evento = new CustomEvent(nombre);
        evento.Add("ronda", ronda);
        evento.Add("valor", valor);
        AnalyticsService.Instance.RecordEvent(evento);
    }
}
