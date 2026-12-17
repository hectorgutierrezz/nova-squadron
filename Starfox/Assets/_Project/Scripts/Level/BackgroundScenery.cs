using UnityEngine;

namespace Starfox.Level
{
    /// <summary>
    /// Decorat de fons del nivell: turons i roques (o torres al sector 3) als costats del corredor
    /// perquè el món no sembli tan buit. Tot es crea a l'inici i no té colliders, és només visual.
    /// </summary>
    public class BackgroundScenery : MonoBehaviour
    {
        [Header("Recorregut del nivell")]
        [SerializeField] private float startZ = 0f;
        [SerializeField] private float endZ = 6950f;
        [SerializeField] private float groundY = -12f;
        [SerializeField] private int randomSeed = 1234;

        [Header("Inici de cada sector (Z)")]
        [SerializeField] private float sector2StartZ = 2375f;
        [SerializeField] private float sector3StartZ = 4750f;

        [Header("Turons")]
        [Tooltip("Un material per sector (1, 2 i 3).")]
        [SerializeField] private Material[] hillMaterials;
        [SerializeField] private float hillSpacing = 70f;
        [SerializeField] private float hillMinX = 100f;
        [SerializeField] private float hillMaxX = 220f;

        [Header("Roques i torres")]
        [SerializeField] private GameObject rockModel;     // sectors 1 i 2
        [SerializeField] private GameObject buildingModel; // sector 3
        [SerializeField] private float propSpacing = 50f;
        [SerializeField] private float propMinX = 55f;
        [SerializeField] private float propMaxX = 130f;

        private void Start()
        {
            // Llavor fixa perquè el decorat surti sempre igual.
            // Es guarda l'estat del Random per no afectar la resta del joc (drops, etc.)
            Random.State oldState = Random.state;
            Random.InitState(randomSeed);

            CreateHills();
            CreateProps();

            Random.state = oldState;
        }

        private void CreateHills()
        {
            for (float z = startZ; z < endZ; z += hillSpacing)
            {
                // Un turó a cada costat
                CreateHill(-1f, z);
                CreateHill(1f, z);
            }
        }

        private void CreateHill(float side, float z)
        {
            GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hill.name = "Hill";
            hill.transform.SetParent(transform);

            // No volem que la nau xoqui amb el decorat
            Destroy(hill.GetComponent<Collider>());

            float width = Random.Range(60f, 120f);
            float height = Random.Range(20f, 55f);
            float x = side * Random.Range(hillMinX, hillMaxX);
            float offsetZ = Random.Range(-20f, 20f);

            // El centre de l'esfera queda a terra, així només se'n veu la meitat de dalt
            hill.transform.position = new Vector3(x, groundY, z + offsetZ);
            hill.transform.localScale = new Vector3(width, height, width * Random.Range(0.8f, 1.3f));

            int sector = GetSector(z);
            if (hillMaterials != null && sector < hillMaterials.Length && hillMaterials[sector] != null)
            {
                hill.GetComponent<Renderer>().sharedMaterial = hillMaterials[sector];
            }
        }

        private void CreateProps()
        {
            for (float z = startZ; z < endZ; z += propSpacing)
            {
                // No n'hi posem a tots els llocs perquè no quedi massa ple
                if (Random.value < 0.4f) continue;

                float side = Random.value < 0.5f ? -1f : 1f;
                float x = side * Random.Range(propMinX, propMaxX);
                Vector3 pos = new Vector3(x, groundY, z + Random.Range(-15f, 15f));
                Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                if (GetSector(z) == 2)
                {
                    if (buildingModel == null) continue;
                    GameObject building = Instantiate(buildingModel, pos, rot, transform);
                    building.transform.localScale = Vector3.one * Random.Range(5f, 8f);
                }
                else
                {
                    if (rockModel == null) continue;
                    // Les roques queden una mica enterrades
                    pos.y += Random.Range(-5f, -1f);
                    GameObject rock = Instantiate(rockModel, pos, rot, transform);
                    rock.transform.localScale = Vector3.one * Random.Range(12f, 25f);
                }
            }
        }

        private int GetSector(float z)
        {
            if (z < sector2StartZ) return 0;
            if (z < sector3StartZ) return 1;
            return 2;
        }
    }
}
