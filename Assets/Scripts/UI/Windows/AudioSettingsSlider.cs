using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioSettingsSlider : MonoBehaviour
{
    public AudioMixer mixer;         // 指向 MainMixer
    public string parameterName;     // Exposed Parameter 名稱 (e.g. "MusicVolume" or "SFXVolume")
    public Slider slider;            // 對應的 UI Slider

    void Start()
    {
        if (slider == null) slider = GetComponent<Slider>();

        float value;
        mixer.GetFloat(parameterName, out value);
        slider.value = Mathf.Pow(10, value / 20); // 轉回 0~1
        slider.onValueChanged.AddListener(SetVolume);
    }

    public void SetVolume(float value)
    {
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20;
        mixer.SetFloat(parameterName, dB);
    }
}
