using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public class EnemyBehaviour : NetworkBehaviour
{
    private Transform player;
    NavMeshAgent agent;
    Renderer render;

    public float speed = 3f;
    public float damage = 25f;
    public float range = 3f;
    public float cooldown = 1f;
    private float nextAttackTime = 0f;
    public float cost = 15f;
    public ulong targetPlayerId;

    // El EnemySpawner los rellena antes de spawnear y en OnNetworkSpawn
    // se pasan a las NetworkVariables (antes de spawnear no se pueden escribir)
    [HideInInspector] public ulong quienLaColoca;
    [HideInInspector] public int equipoDelQueLaColoca;

    public NetworkVariable<ulong> colocadoPor = new NetworkVariable<ulong>();
    public NetworkVariable<int> equipo = new NetworkVariable<int>();

    [Header("Colores")]
    public Material materialAliado;
    public Material materialEnemigo;
    public Material materialContorno;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        render = GetComponent<Renderer>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            colocadoPor.Value = quienLaColoca;
            equipo.Value = equipoDelQueLaColoca;
        }

        // Solo el servidor mueve las tropas, los clientes reciben la posicion por red
        agent.enabled = IsServer;
        agent.speed = speed;

        gameObject.layer = LayerMask.NameToLayer("Tropas" + (equipo.Value + 1));

        // Mis tropas en azul, las del rival en rojo con contorno
        if (colocadoPor.Value == NetworkManager.Singleton.LocalClientId)
            render.materials = new Material[] { materialAliado };
        else
            render.materials = new Material[] { materialEnemigo, materialContorno };
    }

    void Update()
    {
        // En colocacion solo ves tus tropas
        render.enabled = colocadoPor.Value == NetworkManager.Singleton.LocalClientId ||
                         PhaseManager.instance == null ||
                         PhaseManager.instance.fase.Value != Fase.Colocacion;

        if (!IsSpawned || !IsServer || !agent.isOnNavMesh)
            return;

        // Esperar a la fase de disparos
        if (PhaseManager.instance == null ||
            !PhaseManager.instance.faseDisparos.Value)
        {
            agent.isStopped = true;
            return;
        }

        if (player == null)
        {
            if (NetworkManager.Singleton.ConnectedClients
                .ContainsKey(targetPlayerId))
            {
                NetworkObject playerObj = NetworkManager.Singleton
                    .ConnectedClients[targetPlayerId].PlayerObject;

                if (playerObj != null)
                {
                    player = playerObj.transform;
                }
            }
            else
            {
                // Su objetivo se ha ido de la partida
                NetworkObject.Despawn(true);
            }

            return;
        }

        if (Vector3.Distance(transform.position, player.position) <= range)
        {
            agent.isStopped = true;

            if (Time.time >= nextAttackTime)
            {
                Attack();
                nextAttackTime = Time.time + cooldown;
            }
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
    }

    void Attack()
    {
        Health health = player.GetComponent<Health>();

        if (health != null)
        {
            health.QuitarVida((int)damage, colocadoPor.Value);
        }
    }
}
