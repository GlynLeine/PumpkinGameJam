using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class FogSettings : MonoBehaviour
{
    public SettingsScreen settingsScreen;
    
    private Volume m_volume;
    private VolumetricFogVolumeComponent m_volumetricFog;

    private void Start()
    {
        m_volume = GetComponent<Volume>();
        m_volume.profile.TryGet(out m_volumetricFog);
        
        settingsScreen.onSettingsChanged = OnSettingsChanged;
    }

    void OnSettingsChanged()
    {
        m_volumetricFog.resolutionScale.value = settingsScreen.fogResolution;
        m_volumetricFog.resolutionScale.overrideState = true;
        m_volumetricFog.stepCount.value = settingsScreen.fogStepCount;
        m_volumetricFog.stepCount.overrideState = true;
    }
    
    void Update()
    {
        float framerate = 1f / Time.unscaledDeltaTime;
        m_volumetricFog.fogHistoryContribution.value = math.lerp(0.1f, 0.9f, math.saturate(framerate / 60f - 1f));
        m_volumetricFog.fogHistoryContribution.overrideState = true;
    }
}
