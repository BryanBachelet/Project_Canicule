using Canicule.Rooms;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static Canicule.DraftBehavior;

namespace Canicule
{
    public class DraftDataFactory
    {
        private List<Room> m_roomsList = new List<Room>();
        private int m_currentIndexDraft = 0;
        private const int m_maxIndexDraft = 100;
        private bool m_hasMerge;

        public void AddRoom(Room roomStarter)
        {
            if (m_roomsList.Contains(roomStarter))
                return;

            m_roomsList.Add(roomStarter);
        }

        public void AddDraftRoom(DraftObject draft)
        {
            m_roomsList.AddRange(draft.m_rooms);
        }

        public void MergeDraft(DraftObject draftA, DraftObject draftB)
        {
            m_roomsList.AddRange(draftA.m_rooms);
            m_roomsList.AddRange(draftB.m_rooms);
        }

        public void Clear()
        {
            m_roomsList.Clear();
        }

        public DraftObject SpawnDraft()
        {
            if (m_roomsList.Count < 2)
                return null;

            for (int i = 0; i < m_roomsList.Count; i++)
            {
                if (m_roomsList.IndexOf(m_roomsList[i]) != i || m_roomsList[i] == null)
                {
                    m_roomsList.RemoveAt(i);
                    --i;
                }
            }

            DraftObject draft = new DraftObject(m_roomsList.ToArray(), m_currentIndexDraft);

            m_currentIndexDraft = m_currentIndexDraft++ % m_maxIndexDraft;
            return draft;
        }

        public bool HasMerge() { return m_hasMerge; }

        public void SetMerge(bool setMerge) { m_hasMerge = setMerge; }
    }

    public class DraftObject
    {
        public Room[] m_rooms = new Room[0];

        public int id = -1;

        private const int m_defaultDraftIdValue = -1;

        private int m_currentRoomActive;
        public float lastMinTemperature { get; set; }
        public float lastMaxTemperature { get; set; }

        public DraftObject(Room[] roomsArray, int id)
        {
            this.id = id;
            this.m_rooms = roomsArray;
            m_currentRoomActive = m_rooms.Length;
            for (int i = 0; i < m_currentRoomActive; i++)
            {
                if (m_rooms[i] == null) continue;

                ActiveDraftInRoom(m_rooms[i]);
            }
        }

        private void ActiveDraftInRoom(Room room)
        {
            room.SetDraftId(id);
            room.SetRoomAerate();
        }

        private void DeactiveDraftInRoom(Room room)
        {
            room.SetDraftId(m_defaultDraftIdValue);
            room.ResetRoomAeration();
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
                    DeactiveDraftInRoom(room);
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

                DeactiveDraftInRoom(m_rooms[i]);
            }
        }

        public void AddRoom(Room room)
        {
            if (ContainsRoom(room))
                return;

            m_currentRoomActive++;
            ActiveDraftInRoom(room);
            if (m_currentRoomActive > m_rooms.Length)
            {
                Array.Resize(ref m_rooms, m_currentRoomActive);
                m_rooms[m_currentRoomActive - 1] = room;

                return;
            }

            for (int i = 0; i < m_rooms.Length; i++)
            {
                if (m_rooms[i] == null)
                {
                    m_rooms[i] = room;
                    break;
                }
            }
        }
    }

    public class DraftManager : MonoBehaviour
    {
        private List<DraftObject> m_draftData = new List<DraftObject>();
        private DraftDataFactory m_draftFactory = new DraftDataFactory();

        [SerializeField] private float m_reduceDegreePerRoom = .2f;

        private const int m_maxDepthSearchVentilateRoom = 3;
        private const int m_minVentilationRoomCount = 2;

        public float onSlamDrawPauseDuration = 10;
        public UnityEvent<float> OnDraftEnded;

        [Header("Debugs")]
        [SerializeField] private bool m_activeDraftDebugInfo = false;
        [SerializeField] private bool m_activeVisualDraftDebug = false;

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

            float roomDegreeSum = 0;
            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i])
                    continue;

                float degree = draft.m_rooms[i].GetHeatManager().GetDegree();
                roomDegreeSum += degree;

                draft.RegisterTemperature(degree);
            }

            float averageTemperature = roomDegreeSum / draft.GetCurrentRoomActive();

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

            if (m_activeDraftDebugInfo)
                Debug.Log($"[Draft] Draft is has been create. Only {draft.GetCurrentRoomActive()} rooms left in the draft");
        }

        private void FindOpenRoom(Room starterRoom)
        {
            List<Room> excludeRoom = new List<Room>();
            RoomConnection[] roomConnections = starterRoom.GetRoomsConnection();

            m_draftFactory.SetMerge(false);
            m_draftFactory.Clear();

            if (starterRoom.IsRoomAerate())
            {
                DraftObject draft = IsRoomInDraft(starterRoom);
                _MergeDraft(starterRoom, draft, roomConnections);
                return;
            }

            m_draftFactory.AddRoom(starterRoom);
            bool hadMerge = false;


            for (int i = 0; i < roomConnections.Length; i++)
            {
                if (!roomConnections[i].IsDoorOpen() || excludeRoom.Contains(roomConnections[i].roomLink)) continue;

                Room roomLink = roomConnections[i].roomLink;

                if (roomLink.IsADoorOpen(starterRoom))
                {
                    excludeRoom.Add(starterRoom);
                    bool isRoomHasBeenFound = _FindRoomWithAirFlow(roomLink, roomLink.GetRoomsConnection(), ref excludeRoom);

                    if (m_draftFactory.HasMerge())
                    {
                        hadMerge = true;
                        m_draftFactory.SetMerge(false);
                        continue;
                    }

                    if (isRoomHasBeenFound)
                    {
                        m_draftFactory.AddRoom(roomLink);
                    }
                }

                if (roomLink.IsAWindowOpen())
                {
                    m_draftFactory.AddRoom(roomLink);
                }
            }

            if (hadMerge) return;

            CreateDraft();
        }

        private bool _FindRoomWithAirFlow(Room starterRoom, RoomConnection[] roomConnections, ref List<Room> excludeRoom)
        {
            bool hasFoundRoom = false;

            if (starterRoom.IsRoomAerate())
            {
                DraftObject draft = IsRoomInDraft(starterRoom);
                MergeDraftResult result = _MergeDraft(starterRoom, draft, roomConnections);

                return hasFoundRoom;
            }

            for (int i = 0; i < roomConnections.Length; i++)
            {
                if (!roomConnections[i].IsDoorOpen() || excludeRoom.Contains(roomConnections[i].roomLink)) continue;

                Room roomLink = roomConnections[i].roomLink;
                if (!starterRoom.IsRoonVentilate() && !roomLink.IsRoonVentilate())
                {
                    continue;
                }

                //if (roomLink.IsRoomAerate())
                //{
                //    DraftObject draftObject = GetDraft(roomLink.GetDraftID());
                //    m_draftData.Remove(draftObject);
                //    continue;
                //}

                if (roomLink.IsADoorOpen(starterRoom))
                {
                    excludeRoom.Add(starterRoom);
                    bool isRoomHasBeenFound = _FindRoomWithAirFlow(roomLink, roomLink.GetRoomsConnection(), ref excludeRoom);
                    if (isRoomHasBeenFound)
                    {
                        m_draftFactory.AddRoom(roomLink);
                        hasFoundRoom = isRoomHasBeenFound;
                    }
                }

                if (roomLink.IsAWindowOpen())
                {
                    m_draftFactory.AddRoom(roomLink);
                    hasFoundRoom = true;
                }
            }

            return hasFoundRoom;
        }

        private enum MergeDraftResult
        {
            NONE = 0,
            ASSEMBLE = 1,
            MERGE = 2,
        }


        private MergeDraftResult _MergeDraft(Room starterRoom, DraftObject draft, RoomConnection[] roomConnections, int depth = 0)
        {
            depth++;
            if (depth == m_maxDepthSearchVentilateRoom)
                return MergeDraftResult.NONE;

            MergeDraftResult mergeDraftResult = MergeDraftResult.NONE;
            int roomInDraft = 0;
            for (int i = 0; i < roomConnections.Length; i++)
            {
                if (!roomConnections[i].IsDoorOpen())
                {
                    continue;
                }

                Room roomLink = roomConnections[i].roomLink;
                if (draft.ContainsRoom(roomLink))
                {
                    roomInDraft++;
                    if (roomInDraft == roomConnections.Length)
                    {
                        draft.AddRoom(roomLink);
                        m_draftFactory.SetMerge(true);
                        mergeDraftResult = MergeDraftResult.ASSEMBLE;
                    }
                    continue;
                }

                if (!roomLink.IsRoomAerate())
                {
                    if (!roomLink.IsRoonVentilate())
                    {
                        MergeDraftResult result = _MergeDraft(roomLink, draft, roomLink.GetRoomsConnection(), depth);
                        if (result != MergeDraftResult.ASSEMBLE)
                            continue;
                    }

                    draft.AddRoom(roomLink);
                    m_draftFactory.SetMerge(true);
                    mergeDraftResult = MergeDraftResult.ASSEMBLE;
                }
                else
                {
                    DraftObject draftToMerge = IsRoomInDraft(roomLink);
                    if (null == draftToMerge || draftToMerge == draft)
                        continue;

                    m_draftFactory.AddDraftRoom(draftToMerge);
                    m_draftData.Remove(draftToMerge);
                    m_draftFactory.SetMerge(true);
                    mergeDraftResult = MergeDraftResult.MERGE;

                }

            }

            if (mergeDraftResult != MergeDraftResult.MERGE)
                return mergeDraftResult;

            m_draftFactory.AddDraftRoom(draft);
            DraftObject draftObj = m_draftFactory.SpawnDraft();
            if (null == draftObj)
                return mergeDraftResult;

            m_draftData.Remove(draft);
            m_draftData.Add(m_draftFactory.SpawnDraft());
            return mergeDraftResult;
        }

        private DraftObject IsRoomInDraft(Room roomSearch)
        {
            for (int i = 0; i < m_draftData.Count; i++)
            {
                if (m_draftData[i].ContainsRoom(roomSearch))
                {
                    return m_draftData[i];
                }
            }

            return null;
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
            if (!draft.HasEnoughRoom())
            {
                m_draftData.Remove(draft);
                draft.DestroyDraft();
                OnDraftEnded?.Invoke(onSlamDrawPauseDuration);

                if (m_activeDraftDebugInfo)
                    Debug.Log("[Draft] Draft has been destroy");

                return;
            }

            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i] || !_IsRoomShouldBeRevomed(draft.m_rooms[i]))
                    continue;

                if (m_activeDraftDebugInfo)
                    Debug.Log($"[Draft] Room {draft.m_rooms[i].gameObject.name} has been remove");

                draft.RemoveRoom(draft.m_rooms[i]);

                if (m_activeDraftDebugInfo)
                    Debug.Log($"Only {draft.GetCurrentRoomActive()} rooms left in the draft");

                if (!draft.HasEnoughRoom())
                {
                    m_draftData.Remove(draft);
                    draft.DestroyDraft();
                    OnDraftEnded?.Invoke(onSlamDrawPauseDuration);
                    if (m_activeDraftDebugInfo)
                        Debug.Log("[Draft] Draft has been destroy");

                    return;
                }
            }

        }

        private bool _IsRoomShouldBeRevomed(Room roomTested)
        {
            int ventilatedRoomCount = 0;
            int depthFunc = 0;

            if (roomTested.IsRoonVentilate())
            {
                ventilatedRoomCount = 1;
            }

            List<Room> excludeList = new List<Room>();
            FindRoomVentiliate(roomTested, ref ventilatedRoomCount, depthFunc, excludeList);
            return !(ventilatedRoomCount >= 2);
        }


        private void FindRoomVentiliate(Room starter, ref int ventilatedRoomCount, int depth, List<Room> excludeRoom)
        {
            depth++;
            if (depth == m_maxDepthSearchVentilateRoom) return;

            RoomConnection[] roomConnections = starter.GetRoomsConnection();
            for (int i = 0; i < roomConnections.Length; i++)
            {
                Room roomLink = roomConnections[i].roomLink;
                if (!roomConnections[i].IsDoorOpen() || excludeRoom.Contains(roomLink)) continue;

                if (roomLink.IsRoonVentilate())
                {
                    ventilatedRoomCount++;
                    if (ventilatedRoomCount >= m_minVentilationRoomCount)
                    {
                        return;
                    }
                }
                else
                {
                    excludeRoom.Add(starter);
                    FindRoomVentiliate(roomLink, ref ventilatedRoomCount, depth, excludeRoom);
                }
            }
        }

        #region Debugs Functions

        public void OnDrawGizmos()
        {
            if (m_activeVisualDraftDebug)
            {
                for (int i = 0; i < m_draftData.Count; i++)
                {
                    ShowDraftDebug(m_draftData[i]);
                }
            }
        }

        private void ShowDraftDebug(DraftObject draft)
        {
            int firstIndex = 0;
            int lastValidIndex = 0;
            for (int i = 0; i < draft.m_rooms.Length; i++)
            {
                if (null == draft.m_rooms[i])
                {
                    firstIndex++;
                    continue;
                }

                float ratio = GameplayUtils.GetThresholdRatio(draft.lastMinTemperature, draft.lastMaxTemperature, draft.m_rooms[i].GetHeatManager().GetDegree());
                Gizmos.color = Color.Lerp(Color.yellow, Color.red, ratio);
                if (i > firstIndex)
                {
                    int prevIndex = Mathf.Max(i - lastValidIndex, 1);
                    Gizmos.DrawLine(draft.m_rooms[i - prevIndex].transform.position, draft.m_rooms[i].transform.position);
                }
                Gizmos.DrawSphere(draft.m_rooms[i].transform.position, 0.3f);
                lastValidIndex = i;

            }
        }

        #endregion

    }




}

