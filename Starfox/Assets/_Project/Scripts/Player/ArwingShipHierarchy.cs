using UnityEngine;
using Starfox.Core;

namespace Starfox.Player
{
    /// <summary>
    /// Component que manté les referències de la jerarquia interna de la nau Arwing
    /// per a animacions de rotació (banking/pitch), barrel roll, sortides de làser i partícules.
    /// </summary>
    public class ArwingShipHierarchy : MonoBehaviour
    {
        [Header("Contenidor visual (animacions locals i barrel roll)")]
        [Tooltip("Objecte fill que conté la malla visual i que rota amb el moviment i el barrel roll.")]
        [SerializeField] private Transform visualsContainer;

        [Header("Sub-parts de la nau")]
        [SerializeField] private Transform hull;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;

        [Header("Punts de sortida d'armes (Muzzles)")]
        [SerializeField] private Transform leftMuzzle;
        [SerializeField] private Transform rightMuzzle;
        [SerializeField] private Transform centerMuzzle;

        [Header("Efectes de propulsió (Engines)")]
        [SerializeField] private ParticleSystem leftEngineVFX;
        [SerializeField] private ParticleSystem rightEngineVFX;

        // Getters públics per als sistemes de moviment i armes
        public Transform VisualsContainer => visualsContainer != null ? visualsContainer : transform;
        public Transform Hull => hull;
        public Transform LeftWing => leftWing;
        public Transform RightWing => rightWing;

        public Transform LeftMuzzle => leftMuzzle != null ? leftMuzzle : transform;
        public Transform RightMuzzle => rightMuzzle != null ? rightMuzzle : transform;
        public Transform CenterMuzzle => centerMuzzle != null ? centerMuzzle : transform;

        public ParticleSystem LeftEngineVFX => leftEngineVFX;
        public ParticleSystem RightEngineVFX => rightEngineVFX;

        private void Reset()
        {
            // Intent d'auto-assignació en afegir el component
            if (visualsContainer == null)
            {
                var vis = transform.Find("Visuals");
                if (vis != null) visualsContainer = vis;
            }
        }
    }
}
