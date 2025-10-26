using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class CarveTool : MonoBehaviour
{
    public GameObject carveBrush;
    public MeshRenderer carveBrushCanvas;
    public Transform pumpkinOrigin;
    public Camera carveCamera;

    public float brushSize = 0.1f;
    public Transform model;
    
    private bool m_carving;
    private bool m_previousPositionValid;
    private float3 m_previousPosition;

    private void Start()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    private void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
    }

    public void Carve()
    {
        if (!carveBrush.gameObject.activeSelf)
        {
            m_previousPositionValid = false;
        }
        m_carving = true;
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (m_carving)
        {
            float3 currentPosition = transform.position;
            if (!m_previousPositionValid)
            {
                m_previousPosition = currentPosition;
            }
            
            float3 previousPosition = m_previousPosition;

            float3 midPoint = (currentPosition + previousPosition) * 0.5f;
            carveBrush.transform.position = midPoint;
            
            float3 span = currentPosition - previousPosition;
            float distance = math.length(span);
            float3 normal = math.normalize(midPoint - (float3)pumpkinOrigin.position);
            
            Quaternion brushRotation;
            Vector3 brushScale = Vector3.one * brushSize;
            if (distance > 0.0001f)
            {
                float3 direction = span / distance;
                float3 up = math.normalize(math.cross(direction, normal));
                
                brushRotation = Quaternion.LookRotation(normal, up);
                brushScale.x = math.max(distance, brushSize) * 2f;
            }
            else
            {
                brushRotation = Quaternion.LookRotation(normal);
            }

            if (camera == carveCamera)
            {
                carveBrush.transform.rotation = brushRotation;
                carveBrush.transform.localScale = brushScale;
                m_previousPosition = currentPosition;
                m_previousPositionValid = true;
            }
            else
            {
                model.rotation = brushRotation;
                model.localScale = brushScale;
            }
        }
        
        if (camera == carveCamera)
        {
            carveBrush.SetActive(m_carving);
            m_carving = false;
        }
    }

    private void Update()
    {
        // TODO: Create a cursor that uses actual inputs from input mapping.
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 10f) && hit.transform.parent.GetComponent<Pumpkin>() is not null)
        {
            transform.position = hit.point;
        }
        else
        {
            m_carving = false;
            transform.position = ray.origin + ray.direction * 0.4f;
        }
    }
}
