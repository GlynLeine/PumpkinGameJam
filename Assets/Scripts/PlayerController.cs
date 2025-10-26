using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float speed = 1f;
    public float lookSensitivity = 1f;
    public float jumpForce = 10f;

    public float interactionRange = 5f;
    public Action onInteract;
    public Action onEscape;
    [HideInInspector] public bool lockMovement;
    
    public Transform cameraPivot;

    public HUD hudUI;

    public List<Transform> groundedCheckLocations;
    
    private Rigidbody m_rigidbody;
    private float2 m_movementInput;
    private float2 m_lookInput;
    private bool m_jump;

    private bool m_isGrounded;
    
    private bool m_holdInteract;
    private Interactable m_hoveredInteractable;
    
    private void Start()
    {
        hudUI.ActivateWorldScreen();
        m_rigidbody = GetComponent<Rigidbody>();
    }

    private void CheckHovered()
    {
        Ray ray = new(cameraPivot.position, cameraPivot.forward);
        m_hoveredInteractable = Physics.Raycast(ray, out RaycastHit hit, interactionRange) ? hit.transform.parent.GetComponent<Interactable>() : null;
    }
    
    private void OnMove(InputValue value)
    {
        if (lockMovement)
        {
            m_movementInput = float2.zero;
            return;
        }
        
        m_movementInput = value.Get<Vector2>();
        CheckHovered();
    }

    private void OnLook(InputValue value)
    {
        if (lockMovement)
        {
            return;
        }
        
        float2 inputValue = value.Get<Vector2>();
        m_lookInput += inputValue * lookSensitivity;

        if (m_lookInput.x > 360f)
        {
            m_lookInput.x -= 360f;
        }

        m_lookInput.y = math.clamp(m_lookInput.y, -90f, 90f);
        
        cameraPivot.localRotation = quaternion.AxisAngle(math.right(), math.radians(m_lookInput.y));
        transform.rotation = quaternion.AxisAngle(math.up(), math.radians(m_lookInput.x));
        
        CheckHovered();
    }
    
    private void OnJump(InputValue value)
    {
        m_jump = value.isPressed;
    }

    private void OnAttack(InputValue value)
    {
        if (onInteract != null)
        {
            m_holdInteract = value.isPressed;
            return;
        }

        if (!value.isPressed || lockMovement)
        {
            return;
        }
        
        Ray ray = new(cameraPivot.position, cameraPivot.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactionRange))
            return;
            
        hit.transform.parent.GetComponent<Interactable>()?.Interact(this);
    }

    private void OnEscape(InputValue value)
    {
        if (onEscape != null)
        {
            onEscape.Invoke();
            return;
        }

        if (hudUI.menuScreen.activeSelf)
        {
            CloseMenuScreen();
        }
        else
        {
            OpenMenuScreen();
        }
    }

    public void OpenMenuScreen()
    {
        hudUI.ActivateMenuScreen();
        lockMovement = true;
    }

    public void CloseMenuScreen()
    {
        hudUI.ActivateWorldScreen();
        lockMovement = false;
    }
    
    private void Update()
    {
        m_hoveredInteractable?.Hover(this);
        
        if (onInteract != null && m_holdInteract)
        {
            onInteract.Invoke();
        }
    }
    
    private void FixedUpdate()
    {
        if (lockMovement)
        {
            return;
        }

        m_isGrounded = false;
        foreach (Transform checkLocation in groundedCheckLocations)
        {
            if (Physics.Raycast(checkLocation.position, Vector3.down, 0.25f))
            {
                m_isGrounded = true;
                break;
            }
        }
        
        float3 forward = transform.forward;
        float3 right = transform.right;

        float3 existingVelocity = m_rigidbody.linearVelocity;
        
        float3 movementVelocity = m_isGrounded ? (forward * m_movementInput.y * speed) + (right * m_movementInput.x * speed) : new float3(existingVelocity.x, 0f, existingVelocity.z);
        float verticalVelocity = existingVelocity.y;

        if (m_jump)
        {
            if (m_isGrounded)
            {
                verticalVelocity += jumpForce / m_rigidbody.mass;
            }
            m_jump = false;
        }
            
        m_rigidbody.linearVelocity = movementVelocity + verticalVelocity * math.up();
    }
}
