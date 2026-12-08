using Canicule.Rooms;
using UnityEngine;
using FMODUnity;
using System.Collections;
using UnityEngine.UI;
namespace Canicule
{
    public class Door : InteractibleObject
    {
        private Animator m_animator;

        private const string openStateNameAnimator = "Open";
        private const string openingStateNameAnimator = "Opening";

        private DoorGeneral m_doorGeneral;
        [SerializeField] private GameObject m_draftVfx = null;

        [SerializeField] private TimerObject m_timerDrawDraftCloseDoor;
        [SerializeField] private float m_minDoorDraftOffsetTimer = 0;
        [SerializeField] private float m_maxDoorDraftOffsetTimer = 0;
        [SerializeField] private float m_timerBeforeStartSlammingTest = 0;
        [SerializeField] private float m_rateDoorCloseOfDraft = .1f;
        private bool m_isDoorSlamming = false;

        private DoorShareBehavior m_doorShareBehavior;

        //--- Temp ---
        private int m_drawBeforeSucess;

        private StudioEventEmitter m_doorSlamEmitter;

        public override void Start()
        {
          
            base.Start();
        }

        public void InitDoor()
        {
            m_animator = GetComponent<Animator>();
            m_doorGeneral = GetComponentInParent<DoorGeneral>();
            m_doorSlamEmitter = GetComponent<StudioEventEmitter>();

            SetAnimatorBools();
            m_doorShareBehavior = m_doorGeneral.GetDoorShareBehavior();
            m_doorShareBehavior.OnDoorSlam.AddListener(SlamDoor);
            m_doorShareBehavior.OnDraftActive.AddListener(OnDraftActive);
            m_doorShareBehavior.OnDoorChanged.AddListener(OnDoorChangeState);
        }

        public void FillDoorShareData(ref DoorShareData data)
        {
            data.rateDoorSlam = m_rateDoorCloseOfDraft;
            data.minDrawTimerSlam = m_minDoorDraftOffsetTimer;
            data.maxDrawTimerSlam = m_maxDoorDraftOffsetTimer;
            data.timerDrawDraftCloseDoor = m_timerDrawDraftCloseDoor;
            data.timerBeforeStartSlammingTest = m_timerBeforeStartSlammingTest;
        }

        protected override void Interact()
        {
            m_doorShareBehavior.DoorInteraction();
            base.Interact();
        }

        public void OnDoorChangeState(bool state)
        {
            if (state)
            {
                OpenDoor();
            }
            else
            {
                CloseDoor();
            }
        }

        private void OpenDoor()
        {
            SwitchDoorState();
            m_doorGeneral.OnDoorOpened?.Invoke();
        }

        private void CloseDoor()
        {
            SwitchDoorState();
            m_doorGeneral.OnDoorClosed?.Invoke();
        }

        private void SwitchDoorState()
        {
            if (m_doorShareBehavior.IsOpen())
            {
                m_doorGeneral.ActiveTP();
            }
            else
            {
                m_doorGeneral.DeactiveTP();
            }

            SetAnimatorBools();
        }

        public void OnEnable()
        {
            SetAnimatorBools();
        }
  
        private void SetAnimatorBools()
        {
            if (!m_animator || null == m_doorShareBehavior) return;

            m_animator.SetBool(openStateNameAnimator, m_doorShareBehavior.IsOpen());
            m_animator.SetBool(openingStateNameAnimator, m_doorShareBehavior.IsOpen());
            m_animator.Update(TimerManager.GetDeltaTime());
        }

        private void SlamDoor()
        {
            CloseDoor();
            m_isDoorSlamming = true;
        }

        public void OnDoorSlam()
        {
            if (!m_isDoorSlamming) return;

            m_doorSlamEmitter.Play();
            m_isDoorSlamming = false;
        }


        public bool IsDraftActive() { return m_roomOwner.IsRoomAerate(); }
        public bool IsOpen() { return m_doorShareBehavior.IsOpen(); }



        private void OnDraftActive(bool state)
        {
            m_draftVfx.SetActive(state);
        }

        public float GetSlamDoorRate()
        {
            return m_rateDoorCloseOfDraft;
        }

        public TimerObject GetSlamTimerObject()
        {
            return m_timerDrawDraftCloseDoor;
        }
    }
}

