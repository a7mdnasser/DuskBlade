using UnityEngine;

namespace Duskblade
{
    /// <summary>Removes a one-shot particle object after a few seconds.</summary>
    public class AutoDestroy : MonoBehaviour
    {
        public float lifetime = 1.5f;

        void Start()
        {
            Destroy(gameObject, lifetime);
        }
    }
}
