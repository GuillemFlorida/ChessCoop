
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class ShootNetwork : NetworkBehaviour
{
    InputSystem_Actions inputActions;

    [SerializeField] private Transform shootPoint;
    [SerializeField] private float shootRange = 100.0f;
    [SerializeField] private int shootDamage = 40;

    [SerializeField] private bool dispararAJugadores = false;

    [Header("Visuales de Disparo")]
    [SerializeField] private LineRenderer lineRenderer;
    [SerializeField] private float laserDuration = 0.05f;
    [SerializeField] private TextoDano prefabTextoDano;

    private Camera mainCamera;

    private void Awake()
    {
        inputActions = new InputSystem_Actions();

        if (lineRenderer == null)
            lineRenderer = GetComponent<LineRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
            return;

        mainCamera = Camera.main;

        inputActions.Player.Attack.performed += OnAttack;
        inputActions.Enable();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner)
            return;

        inputActions.Player.Attack.performed -= OnAttack;
        inputActions.Disable();
    }

    void OnAttack(InputAction.CallbackContext context)
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null || shootPoint == null)
            return;

        // Solo se dispara en la fase de combate
        if (PhaseManager.instance == null || !PhaseManager.instance.faseDisparos.Value)
            return;

        Vector3 rayOrigin = shootPoint.position;
        Vector3 rayDirection = mainCamera.transform.forward;
        Vector3 rayEndPoint = rayOrigin + (rayDirection * shootRange);

        // Las balas atraviesan tus propias tropas
        int equipo = GetComponent<DatosJugador>().equipo.Value;
        int mascara = ~(1 << LayerMask.NameToLayer("Tropas" + (equipo + 1)));

        if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit hit, shootRange, mascara))
        {
            rayEndPoint = hit.point;

            NetworkObject networkObject = hit.collider.GetComponent<NetworkObject>();

            if (networkObject != null)
            {
                PlayerHitServerRPC(networkObject.NetworkObjectId);
            }
        }

        if (lineRenderer != null)
        {
            ShowLaserRpc(rayOrigin, rayEndPoint);
        }
    }

    private IEnumerator ShowLaser(Vector3 start, Vector3 end)
    {
        lineRenderer.enabled = true;
        lineRenderer.positionCount = 2;
        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);

        yield return new WaitForSeconds(laserDuration);

        lineRenderer.enabled = false;
    }

    [Rpc(SendTo.Server)]
    void PlayerHitServerRPC(ulong id)
    {
        Debug.Log("Has disparado a " + id);

        if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out NetworkObject objetivo))
            return;

        Health vida = objetivo.GetComponent<Health>();
        EnemyBehaviour tropa = objetivo.GetComponent<EnemyBehaviour>();

        if (vida == null || (objetivo.IsPlayerObject && !dispararAJugadores))
            return;

        if (tropa != null && tropa.colocadoPor.Value == OwnerClientId)
            return;

        vida.QuitarVida(shootDamage, OwnerClientId);
        MostrarDanoRpc(objetivo.transform.position, shootDamage);
    }

    // Solo lo ve el que ha disparado
    [Rpc(SendTo.Owner)]
    void MostrarDanoRpc(Vector3 posicion, int dano)
    {
        TextoDano textoDano = Instantiate(prefabTextoDano, posicion + Vector3.up * 1.5f, Quaternion.identity);
        textoDano.Poner("-" + dano);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void ShowLaserRpc(Vector3 start, Vector3 end)
    {
        if (lineRenderer != null)
            StartCoroutine(ShowLaser(start, end));
    }
}