using Canicule.Rooms;
using UnityEngine;
using FMODUnity;
using System.Collections;
namespace Canicule
{
    public class Door : InteractibleObject
    {
        private bool m_bIsDoorOpen = false;
        private Animator m_animator;

        private const string openStateNameAnimator = "Open";
        private const string openingStateNameAnimator = "Opening";

        private DoorGeneral m_doorGeneral;
        [SerializeField] private GameObject m_draftVfx = null;

        [SerializeField] private TimerObject m_timerDrawDraftCloseDoor;
        [SerializeField] private float m_rateDoorCloseOfDraft = .1f;
        private bool m_isDoorSlamming = false;

        //--- Temp ---
        private int m_drawBeforeSucess;

        private StudioEventEmitter m_doorSlamEmitter;

        public override void Start()
        {
            base.Start();
            
            m_animator = GetComponent<Animator>();
            m_doorGeneral = GetComponentInParent<DoorGeneral>();
            m_doorSlamEmitter = GetComponent<StudioEventEmitter>();

            SetAnimatorBools();
            m_roomOwner.OnDraftCreate.AddListener(OnDraftCreated);
            m_roomOwner.OnDraftDelete.AddListener(OnDraftDestroy);
        }

        protected override void Interact()
        {
            if (!m_bIsDoorOpen)
            {
                OpenDoor();
            }
            else
            {
                CloseDoor();
            }
            m_doorGeneral.OpenLinkDoor();

            base.Interact();
        }

        private void OpenDoor()
        {
            m_bIsDoorOpen = true;
            SwitchDoorState();
            m_doorGeneral.OnDoorOpened?.Invoke();
        }

        private void CloseDoor()
        {
            m_bIsDoorOpen = false;
            SwitchDoorState();
            m_doorGeneral.OnDoorClosed?.Invoke();
        }

        private void SwitchDoorState()
        {
            if (m_bIsDoorOpen)
            {
                m_doorGeneral.ActiveTP();
            }
            else
            {
                m_doorGeneral.DeactiveTP();
            }

            SetAnimatorBools();
        }

        public void SetDoorOpen()
        {
            if (!m_bIsDoorOpen)
            {
                OpenDoor();
            }
            else
            {
                CloseDoor();
            }
        }

        public override void Update()
        {
            base.Update();

            if (!m_bIsDoorOpen && !m_roomOwner.gameObject.activeSelf)
            {
                return;
            }
            UpdateDraftDoor();
            
        }

        public void OnEnable()
        {
            SetAnimatorBools();
        }

  
        private void SetAnimatorBools()
        {
            if (!m_animator) return;

            m_animator.SetBool(openStateNameAnimator, m_bIsDoorOpen);
            m_animator.SetBool(openingStateNameAnimator, m_bIsDoorOpen);
            m_animator.Update(Time.deltaTime);
        }

        private void UpdateDraftDoor()
        {
            if (!m_roomOwner.IsRoomAerate() || !IsOpen() || !m_doorGeneral.GetRoonLink().IsRoomAerate()) return;

            if (m_timerDrawDraftCloseDoor.UpdateTimer())
            {
                float draw = Random.Range(0.0f, 1.0f);

                if (m_rateDoorCloseOfDraft > draw)
                {
                    SlamDoor();
                    m_drawBeforeSucess = 0;
                }
                else
                {
                    m_drawBeforeSucess++;
                }
            }
        }

        private void SlamDoor()
        {
            return;

            CloseDoor();
            m_doorGeneral.OpenLinkDoor();
            m_isDoorSlamming = true;
        }

        public void OnDoorSlam()
        {
            if (!m_isDoorSlamming) return;

            m_doorSlamEmitter.Play();
            m_isDoorSlamming = false;
        }


        public bool IsDraftActive() { return m_roomOwner.IsRoomAerate(); }
        public bool IsOpen() { return m_bIsDoorOpen; }


        public void OnDraftCreated()
        {
            if(IsOpen() && m_doorGeneral.GetRoonLink().IsRoomAerate())
            {
                m_draftVfx.SetActive(true);
            }
           
        }
        public void OnDraftDestroy()
        {
            m_draftVfx.SetActive(false);
        }
    }
}

