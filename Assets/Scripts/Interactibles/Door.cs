using Canicule.Rooms;
using UnityEngine;
using FMODUnity;
namespace Canicule
{
    public class Door : InteractibleObject
    {
        private bool m_bIsDoorOpen = false;
        private Animator m_animator;

        private const string openStateNameAnimator = "Open";
        private const string openingStateNameAnimator = "Opening";
        private const string closeStateNameAnimator = "Close";
        private const string closingStateNameAnimator = "Closing";

        private DoorGeneral m_doorGeneral;
        [SerializeField] private GameObject m_draftVfx = null;

        [SerializeField] private TimerObject m_timerDrawDraftCloseDoor;
        [SerializeField] private float m_rateDoorCloseOfDraft = .1f;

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
            m_doorGeneral.OpenLinkDoor();
            if (!m_bIsDoorOpen)
            {
                OpenDoor();
            }
            else
            {
                CloseDoor();
            }

            base.Interact();
        }

        private void OpenDoor()
        {
            m_bIsDoorOpen = true;
            m_doorGeneral.OnDoorOpened?.Invoke();
            SwitchDoorState();
        }

        private void CloseDoor()
        {
            m_bIsDoorOpen = false;
            m_doorGeneral.OnDoorClosed?.Invoke();
            SwitchDoorState();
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

            UpdateAnimatorDoor();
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

        private void UpdateAnimatorDoor()
        {
            if (!m_animator) return;

            m_animator.SetBool(closingStateNameAnimator, !m_bIsDoorOpen);
            m_animator.SetBool(openingStateNameAnimator, m_bIsDoorOpen);
        }
        private void SetAnimatorBools()
        {
            if (!m_animator) return;

            m_animator.SetBool(closeStateNameAnimator, !m_bIsDoorOpen);
            m_animator.SetBool(openStateNameAnimator, m_bIsDoorOpen);
        }

        private void UpdateDraftDoor()
        {
            if (!m_roomOwner.IsRoomAerate()) return;

            if (m_timerDrawDraftCloseDoor.UpdateTimer())
            {
                float draw = Random.Range(0.0f, 1.0f);

                if (m_rateDoorCloseOfDraft > draw)
                {
                    SlamDoor();
                }
            }
        }

        private void SlamDoor()
        {
            CloseDoor();
            m_doorGeneral.OpenLinkDoor();
            m_doorSlamEmitter.Play();
        }

        public bool IsDraftActive() { return m_roomOwner.IsRoomAerate(); }
        public bool IsOpen() { return m_bIsDoorOpen; }


        public void OnDraftCreated()
        {
            if(IsOpen())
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

