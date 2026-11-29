using System;
using UnityEngine;

namespace Canicule
{
    public class CharacterVisualSorting : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer m_playerSpriteRenderer;
        private int m_previousPlayerSortOrder;

        // Debugs
        [SerializeField] private bool b_isDebugActive;


        private void Start()
        {
            m_previousPlayerSortOrder = m_playerSpriteRenderer.sortingOrder;
        }

        private void OnTriggerStay2D(Collider2D collision)
        {
            InteractibleVisualSortSetter interactibleVisualSortSetter = collision?.GetComponent<InteractibleVisualSortSetter>();
            SpriteRenderer collisionSpriteRenderer = interactibleVisualSortSetter?.GetSpriteRenderer();

            if (collisionSpriteRenderer != null)
            {
                if (m_playerSpriteRenderer.sortingOrder <= collisionSpriteRenderer.sortingOrder)
                {
                    //m_previousPlayerSortOrder = m_playerSpriteRenderer.sortingOrder;
                    m_playerSpriteRenderer.sortingOrder = collisionSpriteRenderer.sortingOrder + 1;

                    if (b_isDebugActive)
                    {
                        //DisplayDebugs();
                    }
                }
            }
            else
            {
                //Debug.LogWarning("No sprite renderer was found on " + collision.gameObject.name);
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if(m_playerSpriteRenderer.sortingOrder != m_previousPlayerSortOrder)
            {
                m_playerSpriteRenderer.sortingOrder = m_previousPlayerSortOrder;
            }

            if (b_isDebugActive)
            {
                //DisplayDebugs();
            }
        }

        private void DisplayDebugs()
        {
            Debug.Log("[Sort Order] previous player sort order: " + m_previousPlayerSortOrder);
            Debug.Log("[Sort Order] new player sort order:" + m_playerSpriteRenderer.sortingOrder);
        }
    }
}
