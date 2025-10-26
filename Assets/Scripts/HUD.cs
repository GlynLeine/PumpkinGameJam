using UnityEngine;

public class HUD : MonoBehaviour
{
    public CarveScreenUI carveScreen;
    public GameObject worldScreen;
    public SettingsScreen settingsScreen;
    public GameObject menuScreen;

    public void ActivateCarveScreen()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Confined;
        DeactivateAllScreens();
        carveScreen.gameObject.SetActive(true);
    }
    
    public void ActivateWorldScreen()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        DeactivateAllScreens();
        worldScreen.SetActive(true);
    }
    
    public void ActivateSettingsScreen()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
        DeactivateAllScreens();
        settingsScreen.gameObject.SetActive(true);
    }
    
    public void ActivateMenuScreen()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.Confined;
        DeactivateAllScreens();
        menuScreen.gameObject.SetActive(true);
    }
    
    public void DeactivateAllScreens()
    {
        carveScreen.gameObject.SetActive(false);
        worldScreen.SetActive(false);
        settingsScreen.gameObject.SetActive(false);
        menuScreen.gameObject.SetActive(false);
    }
}
