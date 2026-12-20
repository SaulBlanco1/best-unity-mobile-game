using UnityEngine;
using UnityEngine.UI;

public sealed class VolumeSliderController : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Text valueText;

    private void Start()
    {
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 100f;
        volumeSlider.wholeNumbers = true;
        volumeSlider.SetValueWithoutNotify(GameProgress.VolumePercent);
        UpdateVolume(GameProgress.VolumePercent);
        volumeSlider.onValueChanged.AddListener(UpdateVolume);
    }

    private void OnDestroy()
    {
        volumeSlider.onValueChanged.RemoveListener(UpdateVolume);
        PlayerPrefs.Save();
    }

    private void UpdateVolume(float value)
    {
        GameProgress.SetVolumePercent(value);
        valueText.text = $"{Mathf.RoundToInt(value)}%";
    }
}
