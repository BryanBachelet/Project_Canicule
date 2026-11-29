using Canicule;
using Canicule.Rooms;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Canicule.DraftBehavior;
using static UnityEditor.Progress;

namespace Canicule
{

    public class DraftDataFactory
    {
        private List<Room> m_roomsList = new List<Room>();
        private int m_currentIndexDraft = 0;
        private const int m_maxIndexDraft = 100;
        public void AddRoom(Room roomStarter)
        {
            if (m_roomsList.Contains(roomStarter))
                return;

            m_roomsList.Add(roomStarter);
        }

        public void MergeDraft(DraftObject draft)
        {
            m_roomsList.AddRange(draft.m_rooms);
        }

        public void Clear()
        {
            m_roomsList.Clear();
        }

        public DraftObject SpawnDraft()
        {
            if (m_roomsList.Count < 2)
                return null;

            DraftObject draft = new DraftObject(m_roomsList.ToArray(), m_currentIndexDraft);

            m_currentIndexDraft = m_currentIndexDraft++ % m_maxIndexDraft;
            return draft;
        }
    }

    public class DraftObject
    {
        public Room[] m_rooms = new Room[0];
        public int id;
        private int m_currentRoomActive;
        public float lastMinTemperature { get; set; }
        public float lastMaxTemperature { get; set; }

        public DraftObject(Room[] roomsArray, int id)
        {
            m_rooms = roomsArray;
            this.id = id;
            m_currentRoomActive = m_rooms.Length;

            for (int i = 0; i < m_rooms.Length; i++)
            {
                m_rooms[i].SetDraftId(id);
                m_rooms[i].SetRoomAerate();
            }
        }
        public bool ContainsRoom(Room room)
        {
            for (int i = 0; i < m_rooms.Length; i++)
            {
                if (m_rooms[i] == room)
                {
                    return true;
                }
            }

            return false;
        }

        public void RemoveRoom(Room room)
        {
            for (int i = 0; i < m_rooms.Length; i++)
            {
                if (room == m_rooms[i])
                {
                    room.SetDraftId(-1);
                    room.ResetRoomAeration();
                    m_rooms[i] = null;
                    m_currentRoomActive--;
                }
            }

        }

        public bool HasEnoughRoom()
        {
            return m_currentRoomActive > 1;
        }

        public int GetCurrentRoomActive()
        {
            return m_currentRoomActive;
        }

        public void ResetUpdateData()
        {
            lastMaxTemperature = 0.0f;
            lastMinTemperature = float.MaxValue;
        }

        public void RegisterTemperature(float temperature)
        {
            if (lastMinTemperature > temperature)
            {
                lastMinTemperature = temperature;
            }

            if (lastMaxTemperature < temperature)
            {
                lastMaxTemperature = temperature;
            }
        }

        public void DestroyDraft()
        {
            for (int i = 0; i < m_rooms.Length; i++)
            {
                if (null == m_rooms[i])
                    continue;

                m_rooms[i].SetDraftId(-1);
                m_rooms[i].ResetRoomAeration();
            }
        }
    }

    public class DraftManager : MonoBehaviour
    {
        private List<DraftObject> m_draftData = new List<DraftObject>();
        private DraftDataFactory m_draftFactory = new DraftDataFactory();

        [SerializeField] private float m_reduceDegreePerRoom = .2f;

        [Header("Debugs")]
        [SerializeField] private bool m_activeDraftDebug;

        #region Unity Functions

        public void Update()
        {
            for (int i = 0; i < m_draftData.Count; i++)
            {
                UpdateDraft(m_draftData[i]);
            }
        }

        #endregion

        public void UpdateDraft(DraftObject draft)
        {
            draft.ResetUpdateData();
            float temperatureSum = 0;
            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i])
                    continue;

                float degree = draft.m_rooms[i].GetHeatManager().GetDegree();
                temperatureSum += degree;

                draft.RegisterTemperature(degree);
            }

            float averageTemperature = temperatureSum / draft.GetCurrentRoomActive();

            averageTemperature -= (m_reduceDegreePerRoom * draft.GetCurrentRoomActive());
            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i])
                    continue;

                draft.m_rooms[i].SetDraftTemperature(averageTemperature);
            }
        }



        public void TryCreateDraft(Room starterRoom)
        {
            FindOpenRoom(starterRoom);
        }

        private void CreateDraft()
        {
            DraftObject draft = m_draftFactory.SpawnDraft();
            if (draft == null)
                return;

            m_draftData.Add(draft);

            Debug.Log($"[Draft] Draft is has been create. Only {draft.GetCurrentRoomActive()} rooms left in the draft");
        }

        private void FindOpenRoom(Room starterRoom)
        {
            List<RoomConnection> roomConnectionList = new List<RoomConnection>();
            List<Room> excludeRoom = new List<Room>();
            RoomConnection[] roomConnections = starterRoom.GetRoomsConnection();

            m_draftFactory.Clear();
            m_draftFactory.AddRoom(starterRoom);

            for (int i = 0; i < roomConnections.Length; i++)
            {
                if (!roomConnections[i].IsDoorOpen() || excludeRoom.Contains(roomConnections[i].roomLink)) continue;

                Room roomLink = roomConnections[i].roomLink;

                if (roomLink.IsADoorOpen(starterRoom))
                {
                    excludeRoom.Add(starterRoom);
                    bool isRoundHasBeenFound = _FindRoomWithAirFlow(roomLink, roomLink.GetRoomsConnection(), ref excludeRoom);
                    if (isRoundHasBeenFound)
                    {
                        m_draftFactory.AddRoom(roomLink);
                    }
                }

                if (roomLink.IsAWindowOpen())
                {
                    m_draftFactory.AddRoom(roomLink);
                }
            }

            CreateDraft();
        }

        private bool _FindRoomWithAirFlow(Room starterRoom, RoomConnection[] roomConnections, ref List<Room> excludeRoom)
        {
            bool m_hasFoundRoom = false;
            for (int i = 0; i < roomConnections.Length; i++)
            {
                if (!roomConnections[i].IsDoorOpen() || excludeRoom.Contains(roomConnections[i].roomLink)) continue;

                Room roomLink = roomConnections[i].roomLink;
                if (!starterRoom.IsRoonVentilate() && !roomLink.IsRoonVentilate())
                {
                    continue;
                }

                if (roomLink.IsRoomAerate())
                {
                    DraftObject draftObject = GetDraft(roomLink.GetDraftID());
                    m_draftData.Remove(draftObject);
                    continue;
                }

                if (roomLink.IsADoorOpen(starterRoom))
                {
                    excludeRoom.Add(starterRoom);
                    bool isRoundHasBeenFound = _FindRoomWithAirFlow(roomLink, roomLink.GetRoomsConnection(), ref excludeRoom);
                    if (isRoundHasBeenFound)
                    {
                        m_draftFactory.AddRoom(roomLink);
                        m_hasFoundRoom = true;
                    }
                }

                if (roomLink.IsAWindowOpen())
                {
                    m_draftFactory.AddRoom(roomLink);
                    m_hasFoundRoom = true;
                }
            }

            return m_hasFoundRoom;
        }

        private DraftObject GetDraft(int id)
        {
            for (int i = 0; i < m_draftData.Count; i++)
            {
                if (m_draftData[i].id == id)
                {
                    return m_draftData[i];
                }
            }

            return null;
        }

        public void OnRoomStopVentilated(Room room)
        {
            if (!_IsRoomShouldBeRevomed(room))
            {
                return;
            }

            DraftObject draft = GetDraft(room.GetDraftID());
            if (null == draft)
                return;

            draft.RemoveRoom(room);
            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i]) continue;

                if (!_IsRoomShouldBeRevomed(draft.m_rooms[i]))
                {
                    continue;
                }
                draft.RemoveRoom(draft.m_rooms[i]);
                Debug.Log($"[Draft] Room has been remove. Only {draft.GetCurrentRoomActive()} rooms left in the draft");
                if (!draft.HasEnoughRoom())
                {
                    m_draftData.Remove(draft);
                    draft.DestroyDraft();
                    Debug.Log("[Draft] Draft has been destroy");
                    return;
                }
            }

        }

        private bool _IsRoomShouldBeRevomed(Room roomTested)
        {
            int ventilatedRoomCount = 0;
            RoomConnection[] roomConnections = roomTested.GetRoomsConnection();
            for (int i = 0; i < roomConnections.Length; i++)
            {
                if (!roomConnections[i].IsDoorOpen()) continue;

                Room roomLink = roomConnections[i].roomLink;
                if (roomLink.IsRoonVentilate())
                {
                    ventilatedRoomCount++;
                    if (ventilatedRoomCount >= 2)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        #region Debugs Functions

        public void OnDrawGizmos()
        {
            if (m_activeDraftDebug)
            {
                for (int i = 0; i < m_draftData.Count; i++)
                {
                    ShowDraftDebug(m_draftData[i]);
                }
            }
        }

        private void ShowDraftDebug(DraftObject draft)
        {
            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i])
                    return;

                float ratio = GameplayUtils.GetThresholdRatio(draft.lastMinTemperature, draft.lastMaxTemperature, draft.m_rooms[i].GetHeatManager().GetDegree());
                Gizmos.color = Color.Lerp(Color.yellow, Color.red, ratio);
                Gizmos.DrawSphere(draft.m_rooms[i].transform.position, 0.3f);
                if (i != 0)
                {
                    Gizmos.DrawLine(draft.m_rooms[i - 1].transform.position, draft.m_rooms[i].transform.position);
                }

            }
        }

        #endregion

    }




}

