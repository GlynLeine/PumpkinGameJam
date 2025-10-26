using UnityEngine;
using UnityEngine.UI;

public class CarveScreenUI : MonoBehaviour
{
    public Button exitButton;
    
    private Pumpkin m_boundPumpkin;
    
    public void BindPumpkin(Pumpkin pumpkin)
    {
        m_boundPumpkin = pumpkin;
        exitButton.onClick.RemoveAllListeners();
        exitButton.onClick.AddListener(pumpkin.ReleasePlayerInteraction);
    }

    public void UnbindPumpkin()
    {
        exitButton.onClick.RemoveAllListeners();
        m_boundPumpkin = null;
    }
}
