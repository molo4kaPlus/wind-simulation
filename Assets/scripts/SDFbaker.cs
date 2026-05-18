using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(ParticleGenerator))]
public class SimpleSDFBaker : MonoBehaviour
{
    [Header("Resolution: voxels per unit")]
    public float voxelsPerUnit = 8f;
    
    [Header("Inner Objects")]
    public List<GameObject> innerObjects = new List<GameObject>();
    
    private ParticleGenerator particleGenerator;
    
    void Start()
    {
        particleGenerator = GetComponent<ParticleGenerator>();
        BakeSDF();
    }
    
    public void BakeSDF()
    {
        if (particleGenerator == null)
            particleGenerator = GetComponent<ParticleGenerator>();
        
        Bounds bounds = GetComponent<Renderer>().bounds;
        
        Vector3Int resolution = new Vector3Int(
            Mathf.Max(1, Mathf.RoundToInt(bounds.size.x * voxelsPerUnit)),
            Mathf.Max(1, Mathf.RoundToInt(bounds.size.y * voxelsPerUnit)),
            Mathf.Max(1, Mathf.RoundToInt(bounds.size.z * voxelsPerUnit))
        );
        
        if (particleGenerator.sdfTexture != null)
        {
            DestroyImmediate(particleGenerator.sdfTexture);
        }
        
        Texture3D sdf = new Texture3D(resolution.x, resolution.y, resolution.z, TextureFormat.RFloat, false);
        Color[] pixels = new Color[resolution.x * resolution.y * resolution.z];
        
        for (int z = 0; z < resolution.z; z++)
        {
            for (int y = 0; y < resolution.y; y++)
            {
                for (int x = 0; x < resolution.x; x++)
                {
                    Vector3 worldPos = new Vector3(
                        bounds.min.x + (x / (float)(resolution.x - 1)) * bounds.size.x,
                        bounds.min.y + (y / (float)(resolution.y - 1)) * bounds.size.y,
                        bounds.min.z + (z / (float)(resolution.z - 1)) * bounds.size.z
                    );
                    
                    float value = GetSDF(worldPos, bounds);
                    pixels[x + y * resolution.x + z * resolution.x * resolution.y] = new Color(-value, 0, 0, 1);
                }
            }
        }
        
        sdf.SetPixels(pixels);
        sdf.Apply();
        
        particleGenerator.sdfTexture = sdf;
        particleGenerator.sdfSize = bounds.size;
        particleGenerator.useSDFTargetScale = false;
        
        Debug.Log($"SDF baked: {resolution.x}x{resolution.y}x{resolution.z}, center: {bounds.center}, size: {bounds.size}");
    }
    
    float GetSDF(Vector3 point, Bounds bounds)
    {
        if (!bounds.Contains(point))
            return -1f;
        
        float distToSurface = DistanceToBounds(point, bounds);
        float outerSDF = -distToSurface;
        
        float result = outerSDF;
        
        foreach (GameObject obj in innerObjects)
        {
            if (obj == null) continue;
            
            Vector3 localPoint = obj.transform.InverseTransformPoint(point);
            Collider col = obj.GetComponent<Collider>();
            float innerDist;
            
            if (col is BoxCollider box)
            {
                innerDist = SDFBox(localPoint, box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                innerDist = SDFSphere(localPoint, sphere.center, sphere.radius);
            }
            else
            {
                innerDist = SDFBox(localPoint, Vector3.zero, Vector3.one);
            }
            
            result = Mathf.Max(result, -innerDist);
        }
        
        return result;
    }
    
    float DistanceToBounds(Vector3 point, Bounds bounds)
    {
        Vector3 closest = point;
        closest.x = Mathf.Clamp(closest.x, bounds.min.x, bounds.max.x);
        closest.y = Mathf.Clamp(closest.y, bounds.min.y, bounds.max.y);
        closest.z = Mathf.Clamp(closest.z, bounds.min.z, bounds.max.z);
        return Vector3.Distance(point, closest);
    }
    
    float SDFBox(Vector3 p, Vector3 center, Vector3 size)
    {
        Vector3 q = new Vector3(
            Mathf.Abs(p.x - center.x) - size.x * 0.5f,
            Mathf.Abs(p.y - center.y) - size.y * 0.5f,
            Mathf.Abs(p.z - center.z) - size.z * 0.5f
        );
        
        Vector3 maxQ = Vector3.Max(q, Vector3.zero);
        return maxQ.magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f);
    }
    
    float SDFSphere(Vector3 p, Vector3 center, float radius)
    {
        return Vector3.Distance(p, center) - radius;
    }
}