using UnityEngine;
using UnityEngine.EventSystems;

public class SpawnManager : MonoBehaviour
{
    void Start()
    {

    }

    void Update()
    {
        // Si el raton esta encima de un boton (LISTO) no colocamos tropa
        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject())
        {
            EventManager.onbuttonpressed?.Invoke();
        }
    }
}
