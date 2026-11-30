using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    public static float MouseSensitivity { get; private set; } = 1f;

    [Header("Audio")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TextMeshProUGUI volumeValueText;

    [Header("Controls")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TextMeshProUGUI sensitivityValueText;
    [SerializeField] private SmoothCameraLook smoothCameraLook;

    [Header("Graphics")]
    [SerializeField] private Toggle fullscreenToggle;

    private const string VolumeKey = "Settings_Volume";
    private const string SensitivityKey = "Settings_Sensitivity";
    private const string FullscreenKey = "Settings_Fullscreen";

    private readonly Dictionary<FieldInfo, float> baseSensitivityFields = new Dictionary<FieldInfo, float>();

    private void Awake()
    {
        if (smoothCameraLook == null)
        {
            smoothCameraLook = FindFirstObjectByType<SmoothCameraLook>(FindObjectsInactive.Include);
        }

        CacheBaseSensitivity();
        LoadSettings();
        RegisterListeners();
    }

    private void CacheBaseSensitivity()
    {
        baseSensitivityFields.Clear();
        if (smoothCameraLook == null) return;

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        FieldInfo[] fields = smoothCameraLook.GetType().GetFields(flags);

        for (int i = 0; i < fields.Length; i++)
        {
            FieldInfo f = fields[i];
            if (f.FieldType != typeof(float)) continue;

            string lower = f.Name.ToLowerInvariant();
            if (lower.Contains("sens") || lower.Contains("lookspeed") || lower.Contains("rotationspeed"))
            {
                baseSensitivityFields[f] = (float)f.GetValue(smoothCameraLook);
            }
        }
    }

    private void RegisterListeners()
    {
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(SetVolume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.onValueChanged.RemoveListener(SetSensitivity);
            sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
    }

    public void LoadSettings()
    {
        float savedVolume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        float savedSensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
        bool savedFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

        if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(savedVolume);
        SetVolume(savedVolume);

        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(savedSensitivity);
        SetSensitivity(savedSensitivity);

        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(savedFullscreen);
        SetFullscreen(savedFullscreen);
    }

    public void SetVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        AudioListener.volume = clamped;
        PlayerPrefs.SetFloat(VolumeKey, clamped);

        if (volumeValueText != null)
        {
            volumeValueText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
        }
    }

    public void SetSensitivity(float multiplier)
    {
        MouseSensitivity = Mathf.Clamp(multiplier, 0.1f, 3f);
        PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);

        if (sensitivityValueText != null)
        {
            sensitivityValueText.text = $"{MouseSensitivity:0.0}x";
        }

        if (smoothCameraLook == null)
        {
            smoothCameraLook = FindFirstObjectByType<SmoothCameraLook>(FindObjectsInactive.Include);
            if (smoothCameraLook != null) CacheBaseSensitivity();
        }

        if (smoothCameraLook != null)
        {
            foreach (var entry in baseSensitivityFields)
            {
                entry.Key.SetValue(smoothCameraLook, entry.Value * MouseSensitivity);
            }
        }
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt(FullscreenKey, isFullscreen ? 1 : 0);
    }
}