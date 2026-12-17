using UnityEngine;

// En colocacion se usa la camara libre, en el resto la de tercera persona
public class ControlCamaras : MonoBehaviour
{
    public GameObject freeCam;

    void OnEnable()
    {
        EventManager.onFaseCambiada += FaseCambiada;
    }

    void OnDisable()
    {
        EventManager.onFaseCambiada -= FaseCambiada;
    }

    void FaseCambiada(Fase fase)
    {
        freeCam.SetActive(fase == Fase.Colocacion);
    }
}
