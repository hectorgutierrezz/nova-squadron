using UnityEngine;

namespace Starfox.Core
{
    /// <summary>
    /// Retorna automàticament al pool un efecte visual (ParticleSystem o temporitzador)
    /// quan finalitza la seva durada.
    /// </summary>
    public class PooledAutoReturn : MonoBehaviour
    {
        [SerializeField] private string poolKey = "BombExplosionVFX";
        [SerializeField] private float fallbackLifetime = 2.0f;

        private ParticleSystem cachedParticles;
        private float elapsed;

        private void Awake()
        {
            cachedParticles = GetComponent<ParticleSystem>();
        }

        private void OnEnable()
        {
            elapsed = 0f;
            if (cachedParticles != null)
            {
                cachedParticles.Clear(true);
                cachedParticles.Play(true);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            if (cachedParticles != null)
            {
                if (!cachedParticles.IsAlive(true) && elapsed > 0.05f)
                {
                    ReturnToPool();
                }
                return;
            }

            if (elapsed >= fallbackLifetime)
            {
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            if (ObjectPool.Instance != null && ObjectPool.Instance.HasPool(poolKey))
            {
                ObjectPool.Instance.Despawn(poolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
