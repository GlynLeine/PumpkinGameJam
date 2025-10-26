using UnityEngine;

public class ReplacementPumpkin : MonoBehaviour
{
    public GameObject hoveredVisual;
    public Pumpkin pumpkin;
    public TMPro.TMP_Text hoveredText;
    public Transform center;
    
    private bool m_hovered;
    
    private void OnInteract(PlayerController player)
    {
        pumpkin.ClearCarving();
    }

    private void OnHover(PlayerController player)
    {
        m_hovered = true;
    }

    private void Update()
    {
        hoveredText.gameObject.SetActive(m_hovered);
        if (m_hovered)
        {
            hoveredText.rectTransform.position = Camera.main.WorldToScreenPoint(center.position);
        }
        
        hoveredVisual.SetActive(m_hovered);
        m_hovered = false;
    }
}
