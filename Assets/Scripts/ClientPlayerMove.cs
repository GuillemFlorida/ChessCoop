using Unity.Netcode;
using Unity.Netcode.Components;
using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;
namespace NetcodeDemo
{
    public class ClientPlayerMove : NetworkBehaviour
    {
        [SerializeField]
        CharacterController m_CharacterController;
        [SerializeField]
        ThirdPersonController m_ThirdPersonController;
        [SerializeField]
        PlayerInput m_PlayerInput;
        [Header("Cinemachine")]
        [Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
        public GameObject CinemachineCameraTarget;
        private const string GameSceneName = "FinalGame";

        private void Awake()
        {
            m_PlayerInput.enabled = false;
            m_ThirdPersonController.enabled = false;
            m_CharacterController.enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            enabled = IsClient; // Enable if this is a client.
            if (!IsOwner)
            {
                // Disable if this is not the owner
                SetControllers(false);
                return;
            }

            NetworkManager.Singleton.SceneManager.OnSceneEvent += OnSceneEvent; //Suscribe to scene events
            EventManager.onFaseCambiada += FaseCambiada;

            ConfigureLocalCamera();

            // Enable if this is an owner
            SetControllers(true);
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.OnSceneEvent -= OnSceneEvent;
            }
            EventManager.onFaseCambiada -= FaseCambiada;
            base.OnNetworkDespawn();
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            // When local client finishes loading the scene
            if (sceneEvent.SceneEventType == SceneEventType.LoadComplete && sceneEvent.ClientId == NetworkManager.Singleton.LocalClientId)
            {
                if (sceneEvent.SceneName == GameSceneName)
                {
                    enabled = IsClient; // Enable if this is a client.
                    if (!IsOwner)
                    {
                        // Disable if this is not the owner
                        SetControllers(false);
                        return;
                    }
                    ConfigureLocalCamera();
                    // Los controles los activa la fase de combate
                    SetControllers(false);
                }
            }
        }

        // Solo te puedes mover en la fase de combate
        private void FaseCambiada(Fase fase)
        {
            SetControllers(fase == Fase.Combate);
        }

        // El servidor coloca al jugador en su punto de salida
        [Rpc(SendTo.Owner)]
        public void IrAPosicionRpc(Vector3 posicion, Quaternion rotacion)
        {
            bool estabaActivo = m_CharacterController.enabled;
            m_CharacterController.enabled = false;
            GetComponent<NetworkTransform>().Teleport(posicion, rotacion, transform.localScale);
            m_CharacterController.enabled = estabaActivo;
        }

        private void ConfigureLocalCamera()
        {
            m_ThirdPersonController.FindMainCamera();
            GameObject virtualCameraObject = GameObject.Find("PlayerFollowCamera");
            if (virtualCameraObject != null)
            {
                var vCam3 = virtualCameraObject.GetComponent<Unity.Cinemachine.CinemachineCamera>();
                if (vCam3 != null) vCam3.Follow = CinemachineCameraTarget.transform;
            }
        }

        private void SetControllers(bool enable)
        {
            if (IsOwner)
            {
                Cursor.lockState = enable ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !enable;
            }

            if (!enable)
            {
                enabled = false;
                m_PlayerInput.enabled = false;
                m_CharacterController.enabled = false;
                m_ThirdPersonController.enabled = false;

                if (IsOwner)
                    DejarQuieto();
            }
            else
            {
                m_PlayerInput.enabled = true;
                m_CharacterController.enabled = true;
                m_ThirdPersonController.enabled = true;
            }
        }

        // El ThirdPersonController solo actualiza el Animator mientras esta activo. Si se quitaban
        // los controles en mitad de un salto, el personaje se quedaba en la animacion de "en el aire"
        // hasta el siguiente combate. Aqui lo dejamos quieto y en el suelo.
        private void DejarQuieto()
        {
            Animator animator = GetComponent<Animator>();
            animator.SetFloat("Speed", 0f);
            animator.SetBool("Jump", false);
            animator.SetBool("FreeFall", false);
            animator.SetBool("Grounded", true);

            StarterAssetsInputs input = GetComponent<StarterAssetsInputs>();
            input.jump = false;
            input.sprint = false;
            input.move = Vector2.zero;
        }
    }
}