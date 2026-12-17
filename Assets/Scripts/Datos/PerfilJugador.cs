using System;

// Estadisticas de perfil que se guardan en Cloud Save con la clave "perfil"
[Serializable]
public class PerfilJugador
{
    public int partidasJugadas;
    public int victorias;
    public int derrotas;
    public int enemigosEliminados;
    public int tropasColocadas;
    public int oroGanado;
    public int mejorRonda;
    public int segundosJugados;
}
