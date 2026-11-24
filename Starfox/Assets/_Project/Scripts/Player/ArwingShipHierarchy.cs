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
            // Auto-assignació dels nodes estàndard documentats a ARWING_SETUP.md
            if (visualsContainer == null) visualsContainer = transform.Find("Visuals");
            if (hull == null) hull = transform.Find("Visuals/Hull");
            if (leftWing == null) leftWing = transform.Find("Visuals/LeftWing");
            if (rightWing == null) rightWing = transform.Find("Visuals/RightWing");

            if (leftMuzzle == null) leftMuzzle = transform.Find("Muzzles/LeftMuzzle");
            if (rightMuzzle == null) rightMuzzle = transform.Find("Muzzles/RightMuzzle");
            if (centerMuzzle == null) centerMuzzle = transform.Find("Muzzles/CenterMuzzle");

            if (leftEngineVFX == null)
            {
                Transform leftEngine = transform.Find("Engines/LeftEngineTrail");
                if (leftEngine != null) leftEngineVFX = leftEngine.GetComponent<ParticleSystem>();
            }
            if (rightEngineVFX == null)
            {
                Transform rightEngine = transform.Find("Engines/RightEngineTrail");
                if (rightEngine != null) rightEngineVFX = rightEngine.GetComponent<ParticleSystem>();
            }
        }
    }
}
