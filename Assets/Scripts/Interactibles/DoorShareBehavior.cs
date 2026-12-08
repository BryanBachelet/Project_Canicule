using UnityEngine;
using UnityEngine.Events;

namespace Canicule
{
    public struct DoorShareData
    {
        public DoorGeneral doorGeneralMain;
        public DoorGeneral doorGeneralSecond;
        public float rateDoorSlam;
        public float minDrawTimerSlam;
        public float maxDrawTimerSlam;
        public float timerBeforeStartSlammingTest;
        public TimerObject timerDrawDraftCloseDoor;
    }


    public class DoorShareBehavior
    {
        private DoorGeneral m_doorGeneralMain;
        private DoorGeneral m_doorGeneralSecond;
        private Rooms.Room m_roomMain;
        private Rooms.Room m_roomSecond;

        private bool m_isOpen = false;
        public UnityEvent<bool> OnDoorChanged = new UnityEvent<bool>();

        private float m_rateDoorSlam = 0.0f;
        private TimerObject m_timerDrawDraftCloseDoor;
        public UnityEvent OnDoorSlam = new UnityEvent();

        public UnityEvent<bool> OnDraftActive = new UnityEvent<bool>();
        private float m_baseOffsetOfDraw = 0;
        private float m_durationBeforeStartSlammingTest;
        private float m_timerBeforeStartSlammingTest;
        private bool m_isDraftActive;

        public DoorShareBehavior(DoorShareData shareData)
        {
            m_doorGeneralMain = shareData.doorGeneralMain;
            m_doorGeneralSecond = shareData.doorGeneralSecond;

            m_roomMain = m_doorGeneralMain.m_teleporterCmpt.GetOwnerRoom();
            m_roomSecond = m_doorGeneralSecond.m_teleporterCmpt.GetOwnerRoom();

            m_rateDoorSlam = shareData.rateDoorSlam;
            m_timerDrawDraftCloseDoor = shareData.timerDrawDraftCloseDoor;

            m_baseOffsetOfDraw = Random.Range(shareData.minDrawTimerSlam, shareData.maxDrawTimerSlam);
            m_timerDrawDraftCloseDoor.duration = m_timerDrawDraftCloseDoor.duration + m_baseOffsetOfDraw;
            m_durationBeforeStartSlammingTest = shareData.timerBeforeStartSlammingTest;

            m_roomMain.OnDraftCreate.AddListener(OnDraftCreated);
            m_roomMain.OnDraftDelete.AddListener(OnDraftDestroy);

            m_roomSecond.OnDraftCreate.AddListener(OnDraftCreated);
            m_roomSecond.OnDraftDelete.AddListener(OnDraftDestroy);

            GameManager.GetDraftManager().OnDraftEnded.AddListener(OnAnotherDraftEnded);
        }


        public void UpdateDoorSlam()
        {
            if (!m_roomMain.IsRoomAerate() || !m_isOpen || !m_roomSecond.IsRoomAerate()) return;

            if (m_timerBeforeStartSlammingTest > 0)
            {
                m_timerBeforeStartSlammingTest -= TimerManager.GetDeltaTime();
                Debug.Log($"Too early for the Slam logic. Wait for {m_timerBeforeStartSlammingTest} seconds");
                return;
            }

            if (m_timerDrawDraftCloseDoor.UpdateTimer())
            {
                float draw = Random.Range(0.0f, 1.0f);

                if (m_rateDoorSlam > draw)
                {
                    m_isOpen = false;
                    OnDoorSlam?.Invoke();
                }
            }
        }

        public void DoorInteraction()
        {
            m_isOpen = !m_isOpen;
            OnDoorChanged?.Invoke(m_isOpen);
        }

        public void OnDraftCreated()
        {
            if (!m_isOpen || !m_roomMain.IsRoomAerate() || !m_roomSecond.IsRoomAerate())
            {
                return;
            }

            if(!m_isDraftActive)
            {
                m_timerBeforeStartSlammingTest = m_durationBeforeStartSlammingTest;
            }        
            OnDraftActive?.Invoke(true);
            m_isDraftActive = true;
        }

        public void OnDraftDestroy()
        {
            OnDraftActive?.Invoke(false);
            m_isDraftActive = false;
        }

        public void OnAnotherDraftEnded(float pauseTimer)
        {
            if(m_isDraftActive)
            {
                m_timerBeforeStartSlammingTest = pauseTimer;
                Debug.Log($"Pause Slam logic for {pauseTimer} seconds");
            }
        }

        public bool IsOpen()
        {
            return m_isOpen;
        }
    }

}
