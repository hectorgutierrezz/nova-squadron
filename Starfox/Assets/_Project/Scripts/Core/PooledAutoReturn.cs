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

        private ParticleSystem[] cachedParticles;
        private float elapsed;

        private void Awake()
        {
            cachedParticles = GetComponentsInChildren<ParticleSystem>(true);
        }

        private void OnEnable()
        {
            elapsed = 0f;
            if (cachedParticles != null)
            {
                for (int i = 0; i < cachedParticles.Length; i++)
                {
                    if (cachedParticles[i] != null)
                    {
                        cachedParticles[i].Clear(true);
                        cachedParticles[i].Play(true);
                    }
                }
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            // Límit superior de seguretat (evita fugues si algun ParticleSystem té Looping actiu)
            if (elapsed >= fallbackLifetime)
            {
                ReturnToPool();
                return;
            }

            if (cachedParticles != null && cachedParticles.Length > 0 && elapsed > 0.05f)
            {
                bool anyAlive = false;
                for (int i = 0; i < cachedParticles.Length; i++)
                {
                    if (cachedParticles[i] != null && cachedParticles[i].IsAlive(true))
                    {
                        anyAlive = true;
                        break;
                    }
                }

                if (!anyAlive)
                {
                    ReturnToPool();
                }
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
