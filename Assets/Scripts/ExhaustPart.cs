using UnityEngine;

public class ExhaustPart : MonoBehaviour
{
    [Range(0f, 1f)] public float condition = 0.15f;

    [Header("Visuals")]
    public MeshRenderer meshRenderer;
    public Color rustyTint = new Color(0.45f, 0.25f, 0.15f);
    public Color cleanTint = new Color(0.85f, 0.85f, 0.88f);

    [HideInInspector] public bool isMountedOnBench = false;

    public bool IsFullyRepaired => condition >= 1f;

    private void Awake()
    {
        if (meshRenderer == null) meshRenderer = GetComponentInChildren<MeshRenderer>();
        UpdateVisuals();
    }

    public void Repair(float amount)
    {
        if (IsFullyRepaired) return;

        condition = Mathf.Clamp01(condition + amount);
        UpdateVisuals();
    }

    public void UpdateVisuals()
    {
        if (meshRenderer == null) return;
        else
        {
            meshRenderer.material.color = Color.Lerp(rustyTint, cleanTint, condition);
            
            if (meshRenderer.material.HasProperty("_Smoothness"))
                meshRenderer.material.SetFloat("_Smoothness", Mathf.Lerp(0.1f, 0.85f, condition));
            else if (meshRenderer.material.HasProperty("_Glossiness"))
                meshRenderer.material.SetFloat("_Glossiness", Mathf.Lerp(0.1f, 0.85f, condition));
        }
    }
}