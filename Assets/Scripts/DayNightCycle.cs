using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Light))]
public class DayNightCycle : MonoBehaviour
{
    [Header("Time Settings")]
    public float dayLengthInMinutes = 1f;

    [Range(0f, 24f)]
    public float timeOfDay = 8f;

    [Header("Sun Orientation")]
    public float sunYRotation = -30f;

    [Header("Sun Lighting Settings")]
    public Gradient sunColor;
    public AnimationCurve sunIntensity = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f)
    );

    [Header("Skybox Blending")]
    public Material skyboxMaterial;

    public AnimationCurve skyboxBlend = new AnimationCurve(
        new Keyframe(0f, 1f),
        new Keyframe(0.25f, 0f),
        new Keyframe(0.75f, 0f),
        new Keyframe(1f, 1f)
    );

    [Header("Environment Settings")]
    public Gradient ambientColor;

    public AnimationCurve environmentLightingIntensity = new AnimationCurve(
        new Keyframe(0f, 0.1f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0.1f)
    );
    public AnimationCurve environmentReflectionsIntensity = new AnimationCurve(
        new Keyframe(0f, 0.1f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0.1f)
    );

    public LightController lightController;

    public float lightsOn = 17.5f;
    public float lightsOff = 6.5f;

    private Light sunLight;
    private float lastGIUpdateTime;

    private void OnEnable()
    {
        sunLight = GetComponent<Light>();
    }

    void Update()
    {
        if (Application.isPlaying)
        {
            timeOfDay += Time.deltaTime / (dayLengthInMinutes * 60f) * 24f;
            timeOfDay %= 24f;
        }

        UpdateLighting();
    }

    private void UpdateLighting()
    {
        float sunRotationX = timeOfDay / 24f * 360f - 90f;
        transform.localRotation = Quaternion.Euler(sunRotationX, sunYRotation, 0f);

        float timePercent = timeOfDay / 24f;

        if (sunLight != null)
        {
            sunLight.color = sunColor.Evaluate(timePercent);
            sunLight.intensity = sunIntensity.Evaluate(timePercent);
        }

        if (skyboxMaterial != null)
        {
            skyboxMaterial.SetFloat("_Blend", skyboxBlend.Evaluate(timePercent));

            if (Application.isPlaying && Time.time - lastGIUpdateTime >= 0.25f)
            {
                DynamicGI.UpdateEnvironment();
                lastGIUpdateTime = Time.time;
            }
        }

        if(timeOfDay >= lightsOn || timeOfDay <= lightsOff)
        {
            if (lightController != null)
            {
                lightController.SwitchLights(true);
            }
        }
        else
        {
            if (lightController != null)
            {
                lightController.SwitchLights(false);
            }
        }

        RenderSettings.ambientLight = ambientColor.Evaluate(timePercent);
        RenderSettings.ambientIntensity = environmentLightingIntensity.Evaluate(timePercent);
        RenderSettings.reflectionIntensity = environmentReflectionsIntensity.Evaluate(timePercent);
    }
}