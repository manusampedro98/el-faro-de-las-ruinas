using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            musicSlider.value = GameManager.Instance.MusicVolume;
            sfxSlider.value = GameManager.Instance.SfxVolume;
        }

        musicSlider.onValueChanged.AddListener(v => GameManager.Instance?.SetMusicVolume(v));
        sfxSlider.onValueChanged.AddListener(v => GameManager.Instance?.SetSfxVolume(v));
    }
}
