using Canicule.Temperature;
using UnityEngine;
using UnityEngine.Events;
using System;
using UnityEditor.Localization.Plugins.XLIFF.V20;

namespace Canicule
{
    public class Window : InteractibleObject
    {
        public event Action OnWindowOpen;
        public event Action OnWindowClose;

        private bool m_isWindowClose = true;
        private HeatSource m_heatSource;
        private NightDayManager m_nightDayManager;

        [SerializeField] private float m_heatRatioWindowClose = 0.5f;
        [SerializeField] private float m_heatRatioWindowOpen = 1.0f;

        [SerializeField] private SpriteRenderer m_windowRenderer;
        [SerializeField] private Sprite m_windowOpen;
        [SerializeField] private Sprite m_windowClose;
        [SerializeField] private Sprite m_windowOpenSurvivalBlanket;
        [SerializeField] private Sprite m_windowCloseSurvivalBlanket;

        private bool b_areSurvivalBlanketsInstalled = false;
        private float m_heatRatioReduction = 0f;

        [Header("Safe Area")]
        [SerializeField] private float m_radiusSafeArea = 1.0f;
        [SerializeField] private bool m_activateDebugSafeArea = false;
        private bool m_isSafeAreaActive = false;
        [SerializeField] private GameObject m_vfxDraft;


        #region Unity Methods
        public override void Start()
        {
            base.Start();

            m_heatSource = GetComponent<HeatSource>();
            m_nightDayManager = GameManager.GetNightDayManager();

            GameManager.GetEnvirommentHeatSource()?.OnTemperatureUpdate?.AddListener(OnWindowUpdateTemperature);

            m_roomOwner.OnDraftCreate.AddListener(OnDraftCreated);
            m_roomOwner.OnDraftDelete.AddListener(OnDraftDestroy);
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            GameManager.GetEnvirommentHeatSource()?.OnTemperatureUpdate.RemoveListener(OnWindowUpdateTemperature);
        }

        private void OnEnable()
        {
            OnWindowOpen += ChangeWindowSpriteToOpen;
            OnWindowClose += ChangeWindowSpriteToClose;
            GameManager.GetNightDayManager().OnStartNight += UpdateHeatRatio;
            GameManager.GetNightDayManager().OnEndNight += UpdateHeatRatio;

        }

        private void OnDisable()
        {
            OnWindowOpen -= ChangeWindowSpriteToOpen;
            OnWindowClose -= ChangeWindowSpriteToClose;
            m_nightDayManager.OnStartNight -= UpdateHeatRatio;
            m_nightDayManager.OnEndNight -= UpdateHeatRatio;
        }


        public override void Update()
        {
            base.Update();

            if (m_isWindowClose) return;

            if (m_roomOwner.HasDraft())
            {
                Monster monsterCmpt = GameManager.GetMonster();
                float distance = Vector3.Distance(transform.position, monsterCmpt.transform.position);
                if (distance < m_radiusSafeArea && monsterCmpt.GetState() != (MonsterState.DISAPPEAR) && monsterCmpt.GetState() != (MonsterState.NONE))
                {
                    monsterCmpt.ChangeState(MonsterState.DISAPPEAR);
                }
            }
            else
            {
                m_isSafeAreaActive = false;
            }
        }

        public void OnTriggerEnter(Collider other)
        {
            Monster monsterComp = other.GetComponent<Monster>();
            if (monsterComp && !m_isWindowClose)
            {
                monsterComp.ChangeState(MonsterState.DISAPPEAR);
            }
        }
        #endregion

        #region Interaction Logic
        public override void LaunchInteraction(Transform actor, Interactor interactActorType)
        {
            base.LaunchInteraction(actor, interactActorType);

            m_isWindowClose = !m_isWindowClose;
            WindowInteraction();
        }

        private void WindowInteraction()
        {
            if (m_isWindowClose)
            {
                OnWindowClose?.Invoke();
                m_isSafeAreaActive = false;
                SetHeatRatioWindowClose();
               if(m_vfxDraft.activeSelf) m_vfxDraft.SetActive(false);
            }
            else
            {
                OnWindowOpen?.Invoke();
                SetHeatRatioWindowOpen();
                if (m_roomOwner.IsRoomAerate())
                {
                    m_isSafeAreaActive = true;
                    m_vfxDraft.SetActive(true);
                }
            }
        }
        #endregion

        #region Visual Logic
        public void ChangeWindowSpriteToOpen()
        {
            if (!b_areSurvivalBlanketsInstalled)
            {
                m_windowRenderer.sprite = m_windowOpen;
            }
            else
            {
                m_windowRenderer.sprite = m_windowOpenSurvivalBlanket;
            }
        }

        public void ChangeWindowSpriteToClose()
        {
            if (!b_areSurvivalBlanketsInstalled)
            {
                m_windowRenderer.sprite = m_windowClose;
            }
            else
            {
                m_windowRenderer.sprite = m_windowCloseSurvivalBlanket;
            }
        }

        #endregion

        public void InstallSurvivalBlanket(float reduction)
        {
            b_areSurvivalBlanketsInstalled = true;
            m_heatRatioReduction = reduction;

            if (m_isWindowClose)
            {
                ChangeWindowSpriteToClose();
                SetHeatRatioWindowClose();
            }
            else
            {
                ChangeWindowSpriteToOpen();
            }
        }

        private void SetHeatRatioWindowClose()
        {
            if (!m_heatSource) return;

            float effectiveHeatRatioWindowClose = m_heatRatioWindowClose;

            if (m_nightDayManager && !m_nightDayManager.GetIsNightActive() && b_areSurvivalBlanketsInstalled)
            {
                effectiveHeatRatioWindowClose = m_heatRatioWindowClose - m_heatRatioReduction;
            }

            m_heatSource.SetTemperatureScoreRatio(effectiveHeatRatioWindowClose);
        }

        private void SetHeatRatioWindowOpen()
        {
            m_heatSource.SetTemperatureScoreRatio(m_heatRatioWindowOpen);
        }

        public void UpdateHeatRatio()
        {
            if (m_isWindowClose)
            {
                SetHeatRatioWindowClose();
            }
        }

        private void OnWindowUpdateTemperature(float degree)
        {
            m_heatSource.SetTemperature(degree);
        }

        public HeatSource GetHeatSource() { return m_heatSource; }

        public bool IsOpen() { return !m_isWindowClose; }

        private void OnDraftCreated()
        {
            OnRoomAerated(true);
        }

        private void OnDraftDestroy()
        {
            OnRoomAerated(false);
        }

        public void OnRoomAerated(bool state)
        {
         
            if (!m_isWindowClose)
            {
                m_isSafeAreaActive = state;
                m_vfxDraft.SetActive(state);
            }
            else
            {
                m_isSafeAreaActive = state;
                m_vfxDraft.SetActive(false);
            }

        }

        #region Debug Functions

        public void OnDrawGizmosSelected()
        {
            if (!m_activateDebugSafeArea) return;
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, m_radiusSafeArea);
        }
        #endregion
    }
}
