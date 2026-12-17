using System;
using UnityEngine;

public static class EventManager
{
    public static Action onbuttonpressed;

    public static Action<Fase> onFaseCambiada;
    public static Action<int, int> onVidaCambiada;
    public static Action<int, int> onOroCambiado;
    public static Action<string> onMensaje;
    public static Action<string, int, int> onEventoPartida;
    public static Action<EstadisticasPartida> onPartidaTerminada;
    public static Action<string> onPartidaCancelada;
}
