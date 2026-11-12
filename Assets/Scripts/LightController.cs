using Unity.VisualScripting;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Experimental.GlobalIllumination;

public class LightController : MonoBehaviour
{
    private List<Light> lights = new List<Light>();
    public Material material;
    public Material material2;

    void Start()
    {
        foreach (Light lightObj in GetComponentsInChildren<Light>())
        {
            lights.Add(lightObj);
        }
    }

    public void SwitchLights(bool isOn)
    {
        if (material != null)
        {
            if (isOn)
            {
                material.EnableKeyword("_EMISSION");
                material2.EnableKeyword("_EMISSION");
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material2.DisableKeyword("_EMISSION");
            }
        }
        foreach (Light lightObj in lights)
        {
            lightObj.enabled = isOn;
        }
    }
}
