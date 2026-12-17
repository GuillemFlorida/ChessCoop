using TMPro;
using UnityEngine;

// Va en el prefab TextoDano (Assets/Prefabs). Numero de dano que sube encima del enemigo y desaparece.
public class TextoDano : MonoBehaviour
{
    public TMP_Text texto;
    public float duracion = 0.8f;
    public float velocidadSubida = 1f;

    public void Poner(string valor)
    {
        texto.text = valor;
        Destroy(gameObject, duracion);
    }

    void Update()
    {
        transform.position += Vector3.up * velocidadSubida * Time.deltaTime;

        if (Camera.main != null)
        {
            transform.rotation = Camera.main.transform.rotation;
        }
    }
}
