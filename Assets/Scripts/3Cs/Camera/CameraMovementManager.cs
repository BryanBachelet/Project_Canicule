using UnityEngine;

namespace Canicule
{
    public class CameraMovementManager : MonoBehaviour
    {
        public CameraData cameraData;
        [SerializeField] private Camera m_camera;
        [SerializeField] private GameObject m_target;
        [SerializeField] private float m_cameraLerpSpeed = 8f;
        private ExhaustionManager m_exhaustionManager;
        private CameraStateManager m_cameraStateManager;


        #region Unity Methods
        private void Awake()
        {
            m_exhaustionManager = GameManager.GetExhaustionManager();
            m_cameraStateManager = GetComponent<CameraStateManager>();
        }

        private void Start()
        {
            m_camera.orthographicSize = cameraData.cameraZoomOverExhaustion.Evaluate(0);
        }

        private void Update()
        {
            UpdateCameraZoom();
            UpdateCameraLerpSpeed();
        }

        private void LateUpdate()
        {
            // The camera follows the target only if the camera state is FollowingPlayerTarget
            if(m_cameraStateManager.GetCurrentCameraState() == CameraState.FollowingPlayerTarget)
            {
                CameraFollowsTarget();
            }
        }
        #endregion

        #region Camera Movement Management
        // The camera's position is set to the target's position with a lerp
        private void CameraFollowsTarget()
        {
            Vector3 targetPos = new Vector3(m_target.transform.position.x,
                m_target.transform.position.y,
                m_camera.transform.position.z);

            m_camera.gameObject.transform.position = Vector3.Lerp(m_camera.gameObject.transform.position, 
                targetPos, m_cameraLerpSpeed * TimerManager.GetDeltaTime());
        }

        // Updates camera zoom function of exhaustion ratio
        private void UpdateCameraZoom()
        {
            float start = m_camera.orthographicSize;
            float target = cameraData.cameraZoomOverExhaustion.Evaluate(m_exhaustionManager.exhaustionRatio);
            m_camera.orthographicSize = Mathf.Lerp(start, target, cameraData.zoomLerpSpeed * TimerManager.GetDeltaTime());
        }

        private void UpdateCameraLerpSpeed()
        {
            m_cameraLerpSpeed = cameraData.cameraLerpSpeedOverExhaustion.Evaluate(m_exhaustionManager.exhaustionRatio);
        }
        #endregion

        #region Getter
        public ExhaustionManager GetExhaustionManager()
        {
            return m_exhaustionManager;
        }
        #endregion

    }
}
