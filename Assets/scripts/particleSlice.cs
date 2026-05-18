using UnityEngine;
using System.Runtime.InteropServices;

[RequireComponent(typeof(ParticleGenerator))]
public class ParticleSliceRenderer : MonoBehaviour
{
    [Header("Compute Shader")]
    public ComputeShader sliceComputeShader;
    public ComputeShader clearShader; // Опционально, для очистки текстуры
    
    [Header("Slice Settings")]
    [Range(0f, 1f)]
    public float slicePosition = 0.5f;
    public float sliceThickness = 0.1f;
    public int textureResolution = 256;
    
    [Header("Visualization")]
    public Material displayMaterial;
    public bool showSliceGizmo = true;
    public Color sliceGizmoColor = new Color(0, 1, 1, 0.5f);
    
    [Header("Output")]
    public RenderTexture sliceTexture;
    
    [Header("Debug")]
    public bool saveToFile = false;
    public string fileName = "particle_slice.png";
    
    private ParticleGenerator particleGenerator;
    private ComputeBuffer particleBuffer;
    private Texture2D exportTexture;
    private int renderSliceKernel;
    private int clearKernel = -1;
    
    void Start()
    {
        particleGenerator = GetComponent<ParticleGenerator>();
        
        if (particleGenerator == null)
        {
            Debug.LogError("ParticleSliceRenderer requires ParticleGenerator component!");
            enabled = false;
            return;
        }
        
        if (sliceComputeShader == null)
        {
            Debug.LogError("Please assign a ComputeShader to sliceComputeShader in the inspector!");
            enabled = false;
            return;
        }
        
        renderSliceKernel = sliceComputeShader.FindKernel("RenderSlice");
        
        if (clearShader != null)
        {
            clearKernel = clearShader.FindKernel("ClearTexture");
        }
        
        InitializeSliceTexture();
    }
    
    void InitializeSliceTexture()
    {
        if (sliceTexture != null)
        {
            sliceTexture.Release();
        }
        
        sliceTexture = new RenderTexture(textureResolution, textureResolution, 0, RenderTextureFormat.ARGBFloat);
        sliceTexture.enableRandomWrite = true;
        sliceTexture.filterMode = FilterMode.Bilinear;
        sliceTexture.wrapMode = TextureWrapMode.Clamp;
        sliceTexture.Create();
    }
    
    void Update()
    {
        if (particleGenerator == null || sliceComputeShader == null) return;
        
        // Получаем доступ к буферу частиц
        var bufferField = typeof(ParticleGenerator).GetField("particleBuffer", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        if (bufferField != null)
        {
            particleBuffer = bufferField.GetValue(particleGenerator) as ComputeBuffer;
        }
        
        if (particleBuffer == null) return;
        
        RenderSlice();
        
        if (saveToFile && Input.GetKeyDown(KeyCode.S))
        {
            SaveSliceToFile();
        }
    }
    
    void RenderSlice()
    {
        if (sliceComputeShader == null || particleBuffer == null) return;
        
        // Очищаем текстуру
        ClearTexture();
        
        // Получаем параметры симуляции
        var centerField = typeof(ParticleGenerator).GetField("simulationCenter", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var sizeField = typeof(ParticleGenerator).GetField("simulationSize", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var countField = typeof(ParticleGenerator).GetField("particleCount", 
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        var bufferSizeField = typeof(ParticleGenerator).GetField("bufferSize", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        Vector3 simCenter = Vector3.zero;
        Vector3 simSize = Vector3.one;
        int particleCount = 100;
        int bufferSize = 128;
        
        if (centerField != null) simCenter = (Vector3)centerField.GetValue(particleGenerator);
        if (sizeField != null) simSize = (Vector3)sizeField.GetValue(particleGenerator);
        if (countField != null) particleCount = (int)countField.GetValue(particleGenerator);
        if (bufferSizeField != null) bufferSize = (int)bufferSizeField.GetValue(particleGenerator);
        
        // Вычисляем позицию среза в мировых координатах
        float worldSliceX = Mathf.Lerp(simCenter.x - simSize.x * 0.5f, 
                                       simCenter.x + simSize.x * 0.5f, 
                                       slicePosition);
        
        // Настраиваем compute shader
        sliceComputeShader.SetTexture(renderSliceKernel, "_SliceTexture", sliceTexture);
        sliceComputeShader.SetInt("_TextureResolution", textureResolution);
        sliceComputeShader.SetFloat("_SliceX", worldSliceX);
        sliceComputeShader.SetFloat("_SliceThickness", sliceThickness);
        sliceComputeShader.SetVector("_SimulationCenter", simCenter);
        sliceComputeShader.SetVector("_SimulationSize", simSize);
        sliceComputeShader.SetInt("_ParticleCount", particleCount);
        sliceComputeShader.SetBuffer(renderSliceKernel, "_Particles", particleBuffer);
        
        // Запускаем compute shader - теперь по одной группе на частицу
        int threadGroups = Mathf.CeilToInt(bufferSize / 64.0f);
        sliceComputeShader.Dispatch(renderSliceKernel, threadGroups, 1, 1);
        
        // Отображаем текстуру на материале
        if (displayMaterial != null)
        {
            displayMaterial.mainTexture = sliceTexture;
        }
    }
    
    void ClearTexture()
    {
        if (clearShader != null && clearKernel >= 0)
        {
            clearShader.SetTexture(clearKernel, "_SliceTexture", sliceTexture);
            clearShader.SetInt("_TextureResolution", textureResolution);
            int threadGroups = Mathf.CeilToInt(textureResolution / 8.0f);
            clearShader.Dispatch(clearKernel, threadGroups, threadGroups, 1);
        }
        else
        {
            // Альтернативная очистка через основной шейдер
            if (sliceComputeShader != null)
            {
                int clearKernelAlt = sliceComputeShader.FindKernel("ClearSliceTexture");
                if (clearKernelAlt >= 0)
                {
                    sliceComputeShader.SetTexture(clearKernelAlt, "_SliceTexture", sliceTexture);
                    sliceComputeShader.SetInt("_TextureResolution", textureResolution);
                    int threadGroups = Mathf.CeilToInt(textureResolution / 8.0f);
                    sliceComputeShader.Dispatch(clearKernelAlt, threadGroups, threadGroups, 1);
                }
            }
        }
    }
    
    void SaveSliceToFile()
    {
        if (sliceTexture == null) return;
        
        RenderTexture previousRT = RenderTexture.active;
        RenderTexture.active = sliceTexture;
        
        if (exportTexture == null || exportTexture.width != textureResolution || exportTexture.height != textureResolution)
        {
            exportTexture = new Texture2D(textureResolution, textureResolution, TextureFormat.RGBAFloat, false);
        }
        
        exportTexture.ReadPixels(new Rect(0, 0, textureResolution, textureResolution), 0, 0);
        exportTexture.Apply();
        
        RenderTexture.active = previousRT;
        
        // Конвертируем в PNG
        Texture2D pngTexture = new Texture2D(textureResolution, textureResolution, TextureFormat.RGBA32, false);
        
        Color[] pixels = exportTexture.GetPixels();
        Color[] clampedPixels = new Color[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            clampedPixels[i] = new Color(
                Mathf.Clamp01(pixels[i].r),
                Mathf.Clamp01(pixels[i].g),
                Mathf.Clamp01(pixels[i].b),
                Mathf.Clamp01(pixels[i].a)
            );
        }
        
        pngTexture.SetPixels(clampedPixels);
        pngTexture.Apply();
        
        byte[] bytes = pngTexture.EncodeToPNG();
        string path = Application.dataPath + "/../" + fileName;
        System.IO.File.WriteAllBytes(path, bytes);
        Debug.Log($"Slice saved to: {path}");
        
        Destroy(pngTexture);
        saveToFile = false;
    }
    
    void OnDrawGizmos()
    {
        if (!showSliceGizmo || particleGenerator == null) return;
        
        var centerField = typeof(ParticleGenerator).GetField("simulationCenter", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var sizeField = typeof(ParticleGenerator).GetField("simulationSize", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        Vector3 simCenter = transform.position;
        Vector3 simSize = transform.localScale;
        
        if (centerField != null) simCenter = (Vector3)centerField.GetValue(particleGenerator);
        if (sizeField != null) simSize = (Vector3)sizeField.GetValue(particleGenerator);
        
        float worldSliceX = Mathf.Lerp(simCenter.x - simSize.x * 0.5f, 
                                       simCenter.x + simSize.x * 0.5f, 
                                       slicePosition);
        
        Gizmos.color = sliceGizmoColor;
        Vector3 center = new Vector3(worldSliceX, simCenter.y, simCenter.z);
        Vector3 size = new Vector3(0.01f, simSize.y, simSize.z);
        
        Gizmos.DrawWireCube(center, size);
        Gizmos.color = new Color(sliceGizmoColor.r, sliceGizmoColor.g, sliceGizmoColor.b, 0.2f);
        Gizmos.DrawCube(center, size * 0.9f);
    }
    
    void OnGUI()
    {
        if (sliceTexture == null) return;
        
        int previewSize = Mathf.Min(256, Screen.width / 4);
        
        GUI.Box(new Rect(10, 10, previewSize + 10, previewSize + 80), "Particle Slice (X-axis)");
        GUI.DrawTexture(new Rect(15, 25, previewSize, previewSize), sliceTexture, ScaleMode.ScaleToFit, false);
        
        GUI.Label(new Rect(15, previewSize + 30, previewSize, 20), $"Position: {slicePosition:F2}");
        GUI.Label(new Rect(15, previewSize + 50, previewSize, 20), $"Thickness: {sliceThickness:F2}");
        GUI.Label(new Rect(15, previewSize + 70, previewSize, 20), "Press 'S' to save");
        
        float sliderY = 25;
        GUI.Label(new Rect(previewSize + 30, sliderY, 80, 20), "Position:");
        slicePosition = GUI.HorizontalSlider(new Rect(previewSize + 120, sliderY + 5, 150, 20), slicePosition, 0f, 1f);
        
        sliderY += 30;
        GUI.Label(new Rect(previewSize + 30, sliderY, 80, 20), "Thickness:");
        sliceThickness = GUI.HorizontalSlider(new Rect(previewSize + 120, sliderY + 5, 150, 20), sliceThickness, 0.01f, 0.5f);
    }
    
    void OnDestroy()
    {
        if (sliceTexture != null)
        {
            sliceTexture.Release();
            sliceTexture = null;
        }
        
        if (exportTexture != null)
        {
            Destroy(exportTexture);
        }
    }
}