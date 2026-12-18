using UnityEngine;

namespace SOSXR
{
    public class Toggler : MonoBehaviour
    {
        [SerializeField]
        private GameObject m_gameObject;

        public void Toggle()
        {
            m_gameObject.SetActive(!m_gameObject.activeInHierarchy);
        }
    }
}
