using UnityEngine;

namespace Canicule
{
    public class PCInteractible : InteractibleObject
    {
        private PCUIManager m_pcUIManager;

        public override void Awake()
        {
            base.Awake();
            m_pcUIManager = FindAnyObjectByType<PCUIManager>();
        }

        protected override void Interact()
        {
            base.Interact();

            m_pcUIManager.SwitchPCScreen();
        }
    }
}
