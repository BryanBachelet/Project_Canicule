using UnityEngine;
using Canicule.Temperature;
using System.Collections.Generic;
using UnityEngine.Events;
using System;
namespace Canicule.Rooms
{
    [System.Serializable]
    public class RoomConnection
    {
        public Room roomLink;
        public Teleporter teleporter;

        public RoomConnection(Room room, Teleporter teleporter)
        {
            this.roomLink = room;
            this.teleporter = teleporter;
        }

        public bool IsDoorOpen()
        {
            return teleporter.GetDoorGeneral().IsDoorOpen();
        }
    }

    [DefaultExecutionOrder(-1)]
    public class Room : MonoBehaviour
    {
        [SerializeField] private RoomData m_roomData;
        [SerializeField] private bool m_isStartingRoom = false;

        [Space]
        [SerializeField] private Vector3[] m_appearencePoints;
        [SerializeField] private bool m_showAppearancePoints = false;
        private const float m_appearencePointsRadiusDebug = 0.3f;


        [SerializeField] private HeatManager m_heatManager = new HeatManager();
        private HeatSource m_roomNeighborHeatSource = null;

        private List<RoomConnection> m_roomConnectionArray = new List<RoomConnection>();

        private Window[] m_windowArray;

        private EdgeCollider2D m_edgeCollider;

        [HideInInspector] public UnityEvent OnDraftCreate;
        [HideInInspector] public UnityEvent OnDraftDelete;

        private HeatSource m_draftHeatSource = null;
        private bool m_isVentilate = false;
        private bool m_isAerate = false;
        private int m_draftId;


        #region Unity Functions

        public void OnEnable()
        {
            GameManager.SubcribeToOnGameEventChange(OnGamePhaseChanged);

        }

        public void OnDisable()
        {
            GameManager.UnsubcribeToOnGameEventChange(OnGamePhaseChanged);
        }

        public void Start()
        {
            m_heatManager.InitHeatManager(m_roomData.m_baseTemperature, m_roomData.roomHeatResistance);

            RoomManager roomManager = GameManager.GetRoomManager();
            roomManager.RegisterRoom(this);
            if (m_isStartingRoom)
            {
                roomManager.SetCurrentRoomPlayer(this);
            }
            roomManager.OnPlayerChangeRoom.AddListener(OnPlayerChangedRoom);

            InitializeHeatSource();
            InitializeWindows();
            InitializeEdgeCollider();
        }
        public void Update()
        {
            if (GameManager.GetCurrentGamePhase() == GamePhase.NIGHT)
            {
                m_heatManager.UpdateHeatManager();
                m_roomNeighborHeatSource.SetTemperature(m_heatManager.GetDegree());
            }

        }
        #endregion

        #region Inits Functions

        public void InitializeHeatSource()
        {
            HeatSource[] heatSourcesCmpt = GetComponents<HeatSource>();
            m_draftHeatSource = heatSourcesCmpt[0];
            m_draftHeatSource.DeactiveHeatSource();

            m_roomNeighborHeatSource = heatSourcesCmpt[1];
            m_roomNeighborHeatSource.SetDeactivateAutomaticRegisteringOption(true);
            m_heatManager.UnregisterHeatSource(m_roomNeighborHeatSource);
        }

        public void InitializeWindows()
        {
            m_windowArray = GetComponentsInChildren<Window>();
            for (int i = 0; i < m_windowArray.Length; i++)
            {
                m_windowArray[i].OnWindowOpen += OnDoorWindowOpened;
                m_windowArray[i].OnWindowClose += OnWindowClosed;
            }
        }

        public void InitializeEdgeCollider()
        {
            m_edgeCollider = GetComponentInChildren<EdgeCollider2D>();
            if (!m_edgeCollider)
            {
                Debug.LogWarning("[Collider] Need to add an edgeCollider");
            }
            else
            {
                if (!m_isStartingRoom)
                    m_edgeCollider.enabled = false;
            }
        }

        #endregion


        public void ActivateRoom(Interactor interactor)
        {
            this.gameObject.SetActive(true);
            if (interactor == Interactor.PLAYER)
            {
                GameManager.GetRoomManager().SetCurrentRoomPlayer(this);
            }
            else
            {
                GameManager.GetRoomManager().SetCurrentRoomMonster(this);
            }

        }

        public void DeactivateRoom(Interactor interactor)
        {
            RoomManager roomManager = GameManager.GetRoomManager();
            if (interactor == Interactor.PLAYER && roomManager.GetCurrentRoomMonster() != this ||
                interactor == Interactor.MONSTER && roomManager.GetCurrentRoomPlayer() != this)
            {
                this.gameObject.SetActive(true);
            }

        }

        public void PlayerLeaveRoom()
        {
            if (!m_edgeCollider) return;

            m_edgeCollider.enabled = false;
        }

        public void PlayerEnterRoom()
        {
            if (!m_edgeCollider) return;

            m_edgeCollider.enabled = true;
        }

        public void LinkRoomConnection(RoomConnection roomLink)
        {
            if (m_roomConnectionArray.Contains(roomLink)) return;

            m_roomConnectionArray.Add(roomLink);
            roomLink.teleporter.GetDoorGeneral().OnDoorOpened.AddListener(OnDoorWindowOpened);
            roomLink.teleporter.GetDoorGeneral().OnDoorClosed.AddListener(OnDoorClosed);

            roomLink.roomLink.GetHeatManager().RegisterHeatSource(m_roomNeighborHeatSource);
        }

        public void UnlinkRoomConnection(RoomConnection roomLink)
        {
            if (!m_roomConnectionArray.Contains(roomLink)) return;

            m_roomConnectionArray.Remove(roomLink);
            roomLink.teleporter.GetDoorGeneral().OnDoorOpened.RemoveListener(OnDoorWindowOpened);
            roomLink.teleporter.GetDoorGeneral().OnDoorClosed.RemoveListener(OnDoorClosed);

            roomLink.roomLink.GetHeatManager().UnregisterHeatSource(m_roomNeighborHeatSource);
        }

        public HeatManager GetHeatManager() { return m_heatManager; }

        public float GetRoomDegree() { return m_heatManager.GetDegree(); }

        public Vector3[] GetAppearencePoint() { return m_appearencePoints; }

        public RoomConnection[] GetRoomsConnection() { return m_roomConnectionArray.ToArray(); }


        public void OnDoorWindowOpened()
        {
            bool isWindowOpen = IsAWindowOpen();
            if (isWindowOpen)
            {
                m_isVentilate = true;
            }
            if (IsADoorOpen() && isWindowOpen)
            {
                GameManager.GetDraftManager().TryCreateDraft(this);
            }
        }

        public void OnWindowClosed()
        {
            if (!IsAWindowOpen())
            {
                m_isVentilate = false;
                GameManager.GetDraftManager().OnRoomStopVentilated(this);
            }
        }

        public void OnDoorClosed()
        {
            GameManager.GetDraftManager().OnRoomStopVentilated(this);
        }

        public bool IsAWindowOpen()
        {
            for (int i = 0; i < m_windowArray.Length; i++)
            {
                if (m_windowArray[i].IsOpen())
                    return true;
            }

            return false;
        }

        public Window GetOpenWindow()
        {
            for (int i = 0; i < m_windowArray.Length; i++)
            {
                if (m_windowArray[i].IsOpen())
                    return m_windowArray[i];
            }

            return null;
        }

        public bool IsADoorOpen(Room excludeRoom = null)
        {
            for (int i = 0; i < m_roomConnectionArray.Count; i++)
            {
                if (excludeRoom != m_roomConnectionArray[i].roomLink && m_roomConnectionArray[i].IsDoorOpen())
                {
                    return true;
                }
            }
            return false;
        }

        public RoomConnection GetMatchingRoomConnection(Room roomLink)
        {
            for (int i = 0; i < m_roomConnectionArray.Count; i++)
            {
                if (m_roomConnectionArray[i].roomLink == roomLink)
                {
                    return m_roomConnectionArray[i];
                }
            }

            return null;
        }

        public bool HasDraft()
        {
            for (int i = 0; i < m_roomConnectionArray.Count; i++)
            {
                Teleporter teleporterCmpt = m_roomConnectionArray[i].teleporter;
                if (teleporterCmpt.GetDoorGeneral().HasDraft())
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsRoonVentilate()
        {
            return m_isVentilate;
        }

        public bool IsRoomAerate()
        {
            return m_isAerate;
        }

        public void SetRoomAerate()
        {
            m_isAerate = true;
            m_draftHeatSource.ActiveHeatSource();
            OnDraftCreate?.Invoke();
        }

        public void ResetRoomAeration()
        {
            m_draftHeatSource.DeactiveHeatSource();
            m_isAerate = false;
            OnDraftDelete?.Invoke();
        }

        public void SetDraftTemperature(float temperature)
        {
            m_draftHeatSource.SetTemperature(temperature);
        }

        public void SetDraftId(int id)
        {
            m_draftId = id;
        }
        public int GetDraftID()
        {
            return m_draftId;
        }

        private void OnGamePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.MORNING)
            {
                m_heatManager.SetHeat(GameManager.GetEnvirommentHeatSource().GetMorningTemperature());
            }
        }

        private void OnPlayerChangedRoom(Room room)
        {
            if (room == this)
            {
                PlayerEnterRoom();
            }
            else
            {
                PlayerLeaveRoom();
            }
        }

        #region Debugs Functions

        public void OnDrawGizmosSelected()
        {
            if (m_showAppearancePoints)
            {
                for (int i = 0; i < m_appearencePoints.Length; i++)
                {
                    Gizmos.DrawSphere(m_appearencePoints[i], m_appearencePointsRadiusDebug);
                }
            }
        }

      

        #endregion
    }

}
