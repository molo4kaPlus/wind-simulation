using UnityEngine;
using System.Runtime.InteropServices;

public class ParticleGenerator : MonoBehaviour
{
    [Header("Shaders")]
    public ComputeShader initShader;
    public ComputeShader gridShader;
    public ComputeShader updateShader;
    public Material particleMaterial;

    [Header("Settings")]
    public int particleCount = 100;
    public float particleSize = 0.1f;
    public bool randomSeed = true;
    public int targetFPS = 60;

    [Header("Physics")]
    public Vector3 force = new Vector3(1.0f, 0.0f, 0.0f);
    public Vector3 initialVelocity = new Vector3(0.5f, 0.5f, 0.5f);
    public float interactionRadius = 0.2f;
    public float interactionStrength = 2.0f;

    [Header("SDF Collision")]
    public Texture3D sdfTexture;
    public Transform sdfTarget;
    public Vector3 sdfSize = new Vector3(0.5f, 0.5f, 0.5f);
    public float collisionResponse = 0.5f;
    public bool useSDFTargetScale = false;
    public Vector3 sdfSizeMultiplier = Vector3.one;

    [Header("SDF Debug")]
    public bool showSDFBounds = true;
    public Color sdfBoundsColor = new Color(1, 0, 0, 0.3f);

    private int seed = 42;
    private float timer = 0f;
    private float updateInterval;

    private ComputeBuffer particleBuffer;
    private ComputeBuffer gridHeads;
    private ComputeBuffer gridNext;

    private int updateKernel;
    private int clearKernel;
    private int buildKernel;

    private int bufferSize;

    private Vector3 simulationCenter;
    private Vector3 simulationSize;

    private Vector3Int gridResolution;
    private int totalCells;
    private float cellSize;

    public ComputeBuffer ParticleBuffer => particleBuffer;
    public Vector3 SimulationCenter => simulationCenter;
    public Vector3 SimulationSize => simulationSize;

    [StructLayout(LayoutKind.Sequential)]
    struct Particle
    {
        public Vector3 pos;
        public Vector3 color;
        public Vector3 velocity;
    }

    void Reset()
    {
        force = new Vector3(1.0f, 0.0f, 0.0f);
        initialVelocity = new Vector3(0.5f, 0.5f, 0.5f);
        sdfSize = new Vector3(0.5f, 0.5f, 0.5f);
    }

    void Start()
    {
        updateInterval = 1f / targetFPS;

        if (randomSeed)
            seed = System.DateTime.Now.Ticks.GetHashCode() % 200;

        InitializeSimulationBounds();
        InitializeParticles();
        InitializeGrid();

        if (gridShader != null)
        {
            clearKernel = gridShader.FindKernel("ClearGrid");
            buildKernel = gridShader.FindKernel("BuildGrid");
        }

        if (updateShader != null)
        {
            updateKernel = updateShader.FindKernel("UpdateParticles");
        }

        if (particleMaterial != null)
        {
            particleMaterial.SetBuffer("_Particles", particleBuffer);
            particleMaterial.SetFloat("_ParticleSize", particleSize);
        }
    }

    void InitializeSimulationBounds()
    {
        var renderer = GetComponent<Renderer>();

        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            simulationCenter = bounds.center;
            simulationSize = bounds.size;
        }
        else
        {
            simulationCenter = transform.position;
            simulationSize = transform.localScale;
        }
    }

    void InitializeParticles()
    {
        bufferSize = Mathf.CeilToInt(particleCount / 64.0f) * 64;

        int initKernel = initShader.FindKernel("CSMain");
        int stride = Marshal.SizeOf(typeof(Particle));

        particleBuffer = new ComputeBuffer(bufferSize, stride);

        initShader.SetVector("_SimulationCenter", simulationCenter);
        initShader.SetVector("_SimulationSize", simulationSize);
        initShader.SetInt("_NumParticles", particleCount);
        initShader.SetInt("_Seed", seed);
        initShader.SetVector("_InitialVelocity", initialVelocity);
        initShader.SetBuffer(initKernel, "_Particles", particleBuffer);

        int threadGroups = bufferSize / 64;
        initShader.Dispatch(initKernel, threadGroups, 1, 1);
    }

    void InitializeGrid()
    {
        cellSize = Mathf.Max(0.0001f, interactionRadius);

        gridResolution = new Vector3Int(
            Mathf.Max(1, Mathf.CeilToInt(simulationSize.x / cellSize)),
            Mathf.Max(1, Mathf.CeilToInt(simulationSize.y / cellSize)),
            Mathf.Max(1, Mathf.CeilToInt(simulationSize.z / cellSize))
        );

        totalCells = gridResolution.x * gridResolution.y * gridResolution.z;

        gridHeads = new ComputeBuffer(totalCells, sizeof(int));
        gridNext = new ComputeBuffer(bufferSize, sizeof(int));
    }

    void Update()
    {
        if (updateShader == null || gridShader == null)
            return;

        timer += Time.deltaTime;

        if (timer < updateInterval)
            return;

        timer = 0f;

        DispatchGrid();
        DispatchUpdate();
    }

    void DispatchGrid()
    {
        gridShader.SetVector("_SimulationCenter", simulationCenter);
        gridShader.SetVector("_SimulationSize", simulationSize);
        gridShader.SetInts("_GridResolution", gridResolution.x, gridResolution.y, gridResolution.z);
        gridShader.SetFloat("_CellSize", cellSize);
        gridShader.SetInt("_NumParticles", particleCount);

        gridShader.SetBuffer(clearKernel, "_GridHeads", gridHeads);

        gridShader.SetBuffer(buildKernel, "_GridHeads", gridHeads);
        gridShader.SetBuffer(buildKernel, "_GridNext", gridNext);
        gridShader.SetBuffer(buildKernel, "_Particles", particleBuffer);

        int clearGroups = Mathf.CeilToInt(totalCells / 64.0f);
        int buildGroups = bufferSize / 64;

        gridShader.Dispatch(clearKernel, clearGroups, 1, 1);
        gridShader.Dispatch(buildKernel, buildGroups, 1, 1);
    }

    void DispatchUpdate()
    {
        updateShader.SetFloat("_DeltaTime", updateInterval);
        updateShader.SetFloat("_Time", Time.time);

        updateShader.SetVector("_SimulationCenter", simulationCenter);
        updateShader.SetVector("_SimulationSize", simulationSize);

        updateShader.SetVector("_Force", force);
        updateShader.SetInt("_Seed", seed);
        updateShader.SetInt("_NumParticles", particleCount);

        updateShader.SetFloat("_InteractionRadius", interactionRadius);
        updateShader.SetFloat("_InteractionStrength", interactionStrength);

        updateShader.SetInts("_GridResolution", gridResolution.x, gridResolution.y, gridResolution.z);
        updateShader.SetFloat("_CellSize", cellSize);

        updateShader.SetVector("_InitialVelocity", initialVelocity);

        Vector3 sdfCenter = GetSDFCenter();
        Vector3 currentSDFSize = GetSDFSizeVector();

        if (sdfTexture != null)
            updateShader.SetTexture(updateKernel, "_SDFTexture", sdfTexture);

        updateShader.SetVector("_SDFCenter", sdfCenter);
        updateShader.SetVector("_SDFSize", currentSDFSize);
        updateShader.SetFloat("_CollisionResponse", collisionResponse);

        updateShader.SetBuffer(updateKernel, "_Particles", particleBuffer);
        updateShader.SetBuffer(updateKernel, "_GridHeads", gridHeads);
        updateShader.SetBuffer(updateKernel, "_GridNext", gridNext);

        int threadGroups = bufferSize / 64;
        updateShader.Dispatch(updateKernel, threadGroups, 1, 1);
    }

    Vector3 GetSDFCenter()
    {
        if (sdfTarget != null)
            return sdfTarget.position;

        return simulationCenter;
    }

    Vector3 GetSDFSizeVector()
    {
        if (sdfTarget != null && useSDFTargetScale)
            return Vector3.Scale(sdfTarget.lossyScale, sdfSizeMultiplier);

        return sdfSize;
    }

    void OnRenderObject()
    {
        if (particleMaterial == null || particleBuffer == null)
            return;

        particleMaterial.SetBuffer("_Particles", particleBuffer);
        particleMaterial.SetPass(0);

        Graphics.DrawProceduralNow(
            MeshTopology.Quads,
            4,
            particleCount
        );
    }

    void OnDestroy()
    {
        if (particleBuffer != null)
        {
            particleBuffer.Release();
            particleBuffer = null;
        }

        if (gridHeads != null)
        {
            gridHeads.Release();
            gridHeads = null;
        }

        if (gridNext != null)
        {
            gridNext.Release();
            gridNext = null;
        }
    }

    void OnDrawGizmos()
    {
        if (!showSDFBounds)
            return;

        Vector3 center = GetSDFCenter();
        Vector3 size = GetSDFSizeVector();

        Gizmos.color = sdfBoundsColor;
        Gizmos.DrawWireCube(center, size);

        if (sdfTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, sdfTarget.position);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(center, 0.05f);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!showSDFBounds)
            return;

        Vector3 center = GetSDFCenter();
        Vector3 size = GetSDFSizeVector();

        Gizmos.color = new Color(
            sdfBoundsColor.r,
            sdfBoundsColor.g,
            sdfBoundsColor.b,
            0.1f
        );

        Gizmos.DrawCube(center, size);

        Vector3 halfSize = size * 0.5f;

        Gizmos.color = Color.red;
        Gizmos.DrawLine(
            center - Vector3.right * halfSize.x,
            center + Vector3.right * halfSize.x
        );

        Gizmos.color = Color.green;
        Gizmos.DrawLine(
            center - Vector3.up * halfSize.y,
            center + Vector3.up * halfSize.y
        );

        Gizmos.color = Color.blue;
        Gizmos.DrawLine(
            center - Vector3.forward * halfSize.z,
            center + Vector3.forward * halfSize.z
        );
    }
}