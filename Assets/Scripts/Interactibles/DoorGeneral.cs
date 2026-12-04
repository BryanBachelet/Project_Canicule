using Canicule.Rooms;
using UnityEngine;
using UnityEngine.Events;

namespace Canicule
{
    public class DoorGeneral : MonoBehaviour
    {
        [HideInInspector] public Door m_doorCmpt;
        [HideInInspector] public Teleporter m_teleporterCmpt;
        [HideInInspector] public DoorGeneral m_doorLink;

        [HideInInspector] public UnityEvent OnDoorClosed;
        [HideInInspector] public UnityEvent OnDoorOpened;

        private  DoorShareBehavior m_doorShareBehavior = null;
        private bool m_isMainObject = false;

        #region Unity Functions
        private void Awake()
        {
            m_doorCmpt = GetComponentInChildren<Door>();
            m_teleporterCmpt = GetComponentInChildren<Teleporter>();
            m_doorLink = m_teleporterCmpt.GetDoorTransformLink().GetComponent<DoorGeneral>();

        }

        private void Start()
        {
            InitDoorShareBehavior();
            InitDoorComponents();
        }

        private void Update()
        {
            if (!m_isMainObject) return;

            m_doorShareBehavior.UpdateDoorSlam();
        }

        #endregion

        private void InitDoorShareBehavior()
        {
            if (null == m_doorShareBehavior)
            {
                DoorShareData doorShareData = new DoorShareData();
                doorShareData.doorGeneralMain = this;
                doorShareData.doorGeneralSecond = m_doorLink;
                doorShareData.rateDoorSlam = m_doorCmpt.GetSlamDoorRate();
                doorShareData.timerDrawDraftCloseDoor = m_doorCmpt.GetSlamTimerObject();

                DoorShareBehavior doorShareBehavior = new DoorShareBehavior(doorShareData);
                SetDoorShareData(doorShareBehavior);
                m_doorLink.SetDoorShareData(doorShareBehavior);
                m_isMainObject = true;
            }
            else
            {
                m_isMainObject = false;
            }
        }

        private void InitDoorComponents()
        {
            m_doorCmpt.InitDoor();
            m_teleporterCmpt.InitTeleporter();
        }

        private void SetDoorShareData(DoorShareBehavior doorShareData)
        {
            m_doorShareBehavior = doorShareData;
        }

        public bool HasDraft()
        {
            return m_doorCmpt.IsDraftActive();
        }

        public bool IsDoorOpen() 
        {
            return m_doorCmpt.IsOpen(); 
        }

        public void ActiveTP()
        {
            m_teleporterCmpt.ActiveTeleportCollider();
        }

        public void DeactiveTP()
        {
            m_teleporterCmpt.DeactiveTeleportCollider();
        }

        public DoorShareBehavior GetDoorShareBehavior() 
        {
            return m_doorShareBehavior; 
        }

    }
}
