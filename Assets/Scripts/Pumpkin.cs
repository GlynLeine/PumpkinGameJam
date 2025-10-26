using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

public class Pumpkin : MonoBehaviour
{
    public GameObject hoveredVisual;
    public Transform cameraTargetTransform;
    public Camera carveCamera;
    public CarveTool carveTool;
    public MeshRenderer modelRenderer;
    public Transform center;

    public TMPro.TMP_Text hoveredText;

    enum ClearingStage
    {
        Idle = 0,
        Start,
        Animating
    }

    private ClearingStage m_clearingStage;
    private bool m_hovered;
    private bool m_interactionCaptured;
    private PlayerController m_capturedPlayer;

    private bool m_releasingCapture;
    private float m_cameraLerpTime;

    private RenderTexture m_carveRenderTexture;
    private RenderTexture m_floodfillRenderTexture;
    private RenderTexture m_carveCanvasRenderTexture;

    private RenderTexture m_closedNodesRenderTexture;
    private ComputeBuffer m_openNodesBuffer;
    private ComputeBuffer m_countersBuffer;
    
    private Animator m_animator;

    private ComputeShader m_pumpkinCarveComputeShader;
    private int m_floodfillKernel;
    private int m_carveInputTextureId;
    private int m_floodfillOutputTextureId;
    private int m_closedNodesTextureId;
    private int m_openNodesBufferId;
    private int m_countersBufferId;
    private int m_composeCanvasKernel;
    private int m_floodfillInputTextureId;
    private int m_composeOutputTextureId;

    public RenderTexture carveCanvasTexture
    {
        get { return m_carveCanvasRenderTexture; }
    }

    public void ClearCarving()
    {
        m_animator.Play("ReplacePumpkin");
        m_clearingStage = ClearingStage.Start;
    }
    
    private void Start()
    {
        m_animator = GetComponent<Animator>();
        m_animator.StopPlayback();
        hoveredVisual.SetActive(false);
        carveTool.gameObject.SetActive(false);
        carveCamera.gameObject.SetActive(false);

        m_carveRenderTexture = new RenderTexture(256, 256, GraphicsFormat.R8_UNorm, GraphicsFormat.D16_UNorm)
        {
            name = "carveRenderTexture"
        };
        m_carveRenderTexture.Create();
        ClearRenderTexture(m_carveRenderTexture, Color.black);
        carveCamera.targetTexture = m_carveRenderTexture;

        modelRenderer.material.SetVector("_ProjectionDirection", cameraTargetTransform.forward);
        modelRenderer.material.SetVector("_ProjectionOrigin", cameraTargetTransform.position);

        m_floodfillRenderTexture = new RenderTexture(256, 256, GraphicsFormat.R8_UNorm, GraphicsFormat.None)
        {
            enableRandomWrite = true,
            name = "floodfillRenderTexture"
        };
        m_floodfillRenderTexture.Create();
        ClearRenderTexture(m_floodfillRenderTexture, Color.black);

        m_carveCanvasRenderTexture = new RenderTexture(256, 256, GraphicsFormat.R8_UNorm, GraphicsFormat.None)
        {
            enableRandomWrite = true,
            name = "carveCanvasRenderTexture"
        };
        m_carveCanvasRenderTexture.Create();
        ClearRenderTexture(m_carveCanvasRenderTexture, Color.black);
        carveTool.carveBrushCanvas.material.mainTexture = m_carveCanvasRenderTexture;
        modelRenderer.material.SetTexture("_CarveTexture", m_carveCanvasRenderTexture);

        m_closedNodesRenderTexture = new RenderTexture(256, 256, GraphicsFormat.R32_UInt, GraphicsFormat.None)
        {
            enableRandomWrite = true,
            name = "closedNodesRenderTexture"
        };
        m_closedNodesRenderTexture.Create();
        ClearRenderTexture(m_closedNodesRenderTexture, Color.black);

        m_openNodesBuffer = new ComputeBuffer(256 * 256, sizeof(uint) * 2, ComputeBufferType.Default);
        m_countersBuffer = new ComputeBuffer(1, sizeof(uint), ComputeBufferType.Raw);
        m_countersBuffer.SetData(new[] { (uint)m_openNodesBuffer.count });

        m_pumpkinCarveComputeShader = Resources.Load<ComputeShader>("Compute Shaders/PumpkinCarve");

        m_floodfillKernel = m_pumpkinCarveComputeShader.FindKernel("floodfill");
        m_carveInputTextureId = Shader.PropertyToID("carveInput");
        m_floodfillOutputTextureId = Shader.PropertyToID("floodfillOutput");
        m_closedNodesTextureId = Shader.PropertyToID("closedNodes");
        m_openNodesBufferId = Shader.PropertyToID("openNodes");
        m_countersBufferId = Shader.PropertyToID("counters");

        m_composeCanvasKernel = m_pumpkinCarveComputeShader.FindKernel("compose");
        m_floodfillInputTextureId = Shader.PropertyToID("floodfillInput");
        m_composeOutputTextureId = Shader.PropertyToID("composeOutput");

        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
    }

    private void OnDestroy()
    {
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;

        m_floodfillRenderTexture.Release();
        m_carveRenderTexture.Release();
        m_openNodesBuffer.Dispose();
        m_countersBuffer.Dispose();
    }

    private void UpdateCarving()
    {
        ClearRenderTexture(m_floodfillRenderTexture, Color.black);
        ClearRenderTexture(m_carveCanvasRenderTexture, Color.black);
        ClearRenderTexture(m_closedNodesRenderTexture, Color.black);
        m_countersBuffer.SetData(new[] { (uint)m_openNodesBuffer.count });

        m_pumpkinCarveComputeShader.SetTexture(m_floodfillKernel, m_carveInputTextureId, m_carveRenderTexture);
        m_pumpkinCarveComputeShader.SetTexture(m_floodfillKernel, m_floodfillOutputTextureId, m_floodfillRenderTexture);
        m_pumpkinCarveComputeShader.SetTexture(m_floodfillKernel, m_closedNodesTextureId, m_closedNodesRenderTexture);
        m_pumpkinCarveComputeShader.SetBuffer(m_floodfillKernel, m_openNodesBufferId, m_openNodesBuffer);
        m_pumpkinCarveComputeShader.SetBuffer(m_floodfillKernel, m_countersBufferId, m_countersBuffer);
        m_pumpkinCarveComputeShader.Dispatch(m_floodfillKernel, 1, 1, 1);

        m_pumpkinCarveComputeShader.SetTexture(m_composeCanvasKernel, m_carveInputTextureId, m_carveRenderTexture);
        m_pumpkinCarveComputeShader.SetTexture(m_composeCanvasKernel, m_floodfillInputTextureId,
            m_floodfillRenderTexture);
        m_pumpkinCarveComputeShader.SetTexture(m_composeCanvasKernel, m_composeOutputTextureId,
            m_carveCanvasRenderTexture);
        m_pumpkinCarveComputeShader.Dispatch(m_composeCanvasKernel, 8, 8, 1);
    }
    
    private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera != carveCamera)
        {
            return;
        }
        
        UpdateCarving();
    }

    private void OnInteract(PlayerController player)
    {
        CapturePlayerInteraction(player);
    }

    private void OnHover(PlayerController player)
    {
        m_hovered = true;
    }

    private void ClearRenderTexture(RenderTexture renderTexture, Color color)
    {
        RenderTexture rt = RenderTexture.active;
        RenderTexture.active = renderTexture;
        GL.Clear(false, true, color);
        RenderTexture.active = rt;
    }

    private void CapturePlayerInteraction(PlayerController player)
    {
        m_capturedPlayer = player;
        m_interactionCaptured = true;
        player.lockMovement = true;
        player.onInteract = OnPlayerInteract;
        player.onEscape = ReleasePlayerInteraction;
        Cursor.lockState = CursorLockMode.Confined;
        m_cameraLerpTime = 0.0f;
        m_releasingCapture = false;
        player.hudUI.DeactivateAllScreens();
        player.hudUI.carveScreen.BindPumpkin(this);
    }

    public void ReleasePlayerInteraction()
    {
        m_releasingCapture = true;
        m_cameraLerpTime = 0.0f;
        m_capturedPlayer.hudUI.DeactivateAllScreens();
        m_capturedPlayer.hudUI.carveScreen.UnbindPumpkin();
        carveTool.gameObject.SetActive(false);
        carveCamera.gameObject.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnPlayerInteract()
    {
        if (m_cameraLerpTime < 1f)
        {
            return;
        }

        carveTool.Carve();
    }

    private void Update()
    {
        modelRenderer.material.SetVector("_ProjectionDirection", cameraTargetTransform.forward);
        modelRenderer.material.SetVector("_ProjectionOrigin", cameraTargetTransform.position);
        
        if (m_clearingStage != ClearingStage.Idle)
        {
            AnimatorStateInfo stateInfo = m_animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.IsName("Idle"))
            {
                if (m_clearingStage == ClearingStage.Animating)
                {
                    ClearRenderTexture(m_carveRenderTexture, Color.black);
                    UpdateCarving();
                    m_clearingStage = ClearingStage.Idle;
                }
            }
            else
            {
                m_clearingStage = ClearingStage.Animating;
            }
            return;
        }
        
        if (m_hovered && !m_interactionCaptured)
        {
            hoveredText.rectTransform.position = Camera.main.WorldToScreenPoint(center.position);
            hoveredText.gameObject.SetActive(true);
            hoveredVisual.SetActive(true);
        }
        else
        {
            hoveredText.gameObject.SetActive(false);
            hoveredVisual.SetActive(false);
        }

        m_hovered = false;

        if (!m_interactionCaptured)
        {
            return;
        }

        if (m_cameraLerpTime > 1f)
        {
            return;
        }

        float lerpTime = math.saturate(m_cameraLerpTime += Time.deltaTime);

        Transform cameraTransform = Camera.main.transform;
        if (m_releasingCapture)
        {
            cameraTransform.position =
                math.lerp(cameraTargetTransform.position, m_capturedPlayer.cameraPivot.position, lerpTime);
            cameraTransform.rotation =
                math.slerp(cameraTargetTransform.rotation, m_capturedPlayer.cameraPivot.rotation, lerpTime);

            if (m_cameraLerpTime > 1.0f)
            {
                m_capturedPlayer.lockMovement = false;
                m_capturedPlayer.onInteract = null;
                m_capturedPlayer.onEscape = null;
                m_interactionCaptured = false;
                m_capturedPlayer.hudUI.ActivateWorldScreen();
                m_capturedPlayer = null;
            }
        }
        else
        {
            cameraTransform.position =
                math.lerp(m_capturedPlayer.cameraPivot.position, cameraTargetTransform.position, lerpTime);
            cameraTransform.rotation =
                math.slerp(m_capturedPlayer.cameraPivot.rotation, cameraTargetTransform.rotation, lerpTime);

            if (m_cameraLerpTime > 1.0f)
            {
                m_capturedPlayer.hudUI.ActivateCarveScreen();
                carveTool.gameObject.SetActive(true);
                carveCamera.gameObject.SetActive(true);
            }
        }
    }
}