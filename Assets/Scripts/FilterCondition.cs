using UnityEngine;

public class FilterCondition : MonoBehaviour
{
    [Header("Condition Settings")]
    [Range(0f, 100f)]
    public float condition = 25f;

    [Header("Material Color")]
    [SerializeField] private Color dirtyMaterialColor = new Color(0.18f, 0.16f, 0.15f);
    [SerializeField] private Color cleanMaterialColor = Color.white;
    [SerializeField] private bool useInitialMaterialColorAsClean = true;

    [Header("Floating Text Display")]
    [SerializeField] private Vector3 textOffset = new Vector3(0f, 0.25f, 0f);
    [SerializeField] private float characterSize = 0.025f;
    [SerializeField] private int fontSize = 48;
    [SerializeField] private Color dirtyColor = new Color(0.9f, 0.25f, 0.2f);
    [SerializeField] private Color cleanColor = new Color(0.2f, 0.9f, 0.3f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private bool isOnCleaningPad = false;
    private GameObject labelObject;
    private TextMesh textMesh;
    private Camera mainCam;
    private float lastAppliedCondition = -1f;

    private Renderer[] filterRenderers;
    private Color[][] initialMatColors;
    private MaterialPropertyBlock propBlock;

    public bool IsClean => condition >= 99.9f;
    public bool IsOnCleaningPad => isOnCleaningPad;

    private void Awake()
    {
        CacheRenderers();
        CreateFloatingLabel();
        UpdateVisuals(true);
    }

    private void OnValidate()
    {
        if (Application.isPlaying && filterRenderers != null)
        {
            UpdateVisuals(true);
        }
    }

    private void OnDisable()
    {
        isOnCleaningPad = false;
        if (labelObject != null)
        {
            labelObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (!Mathf.Approximately(condition, lastAppliedCondition))
        {
            UpdateVisuals(false);
        }

        if (labelObject == null) return;

        if (!isOnCleaningPad)
        {
            if (labelObject.activeSelf)
                labelObject.SetActive(false);
            return;
        }

        if (!labelObject.activeSelf)
            labelObject.SetActive(true);

        labelObject.transform.position = transform.position + textOffset;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
        {
            Vector3 lookDir = labelObject.transform.position - mainCam.transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                labelObject.transform.rotation = Quaternion.LookRotation(lookDir);
            }
        }
    }

    public void SetOnCleaningPad(bool onPad)
    {
        isOnCleaningPad = onPad;
        if (isOnCleaningPad)
        {
            UpdateVisuals(true);
        }
        else if (labelObject != null)
        {
            labelObject.SetActive(false);
        }
    }

    public void Clean(float amount)
    {
        SetCondition(condition + Mathf.Abs(amount));
    }

    public void Dirty(float amount)
    {
        SetCondition(condition - Mathf.Abs(amount));
    }

    public void SetCondition(float value)
    {
        condition = Mathf.Clamp(value, 0f, 100f);
        UpdateVisuals(true);
        PCJobManager.NotifyCarStateChanged();
    }

    private void CacheRenderers()
    {
        propBlock = new MaterialPropertyBlock();
        filterRenderers = GetComponentsInChildren<Renderer>(true);
        initialMatColors = new Color[filterRenderers.Length][];

        for (int i = 0; i < filterRenderers.Length; i++)
        {
            Material[] mats = filterRenderers[i].sharedMaterials;
            initialMatColors[i] = new Color[mats.Length];

            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null)
                {
                    initialMatColors[i][m] = cleanMaterialColor;
                }
                else if (mat.HasProperty(BaseColorId))
                {
                    initialMatColors[i][m] = mat.GetColor(BaseColorId);
                }
                else if (mat.HasProperty(ColorId))
                {
                    initialMatColors[i][m] = mat.GetColor(ColorId);
                }
                else
                {
                    initialMatColors[i][m] = cleanMaterialColor;
                }
            }
        }
    }

    private void CreateFloatingLabel()
    {
        labelObject = new GameObject("FilterConditionLabel");
        labelObject.transform.SetParent(transform);
        labelObject.layer = 2;

        textMesh = labelObject.AddComponent<TextMesh>();
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.fontSize = fontSize;
        textMesh.characterSize = characterSize;
        textMesh.fontStyle = FontStyle.Bold;

        labelObject.SetActive(false);
    }

    private void UpdateVisuals(bool force)
    {
        if (!force && Mathf.Approximately(condition, lastAppliedCondition)) return;

        lastAppliedCondition = condition;
        float t = condition / 100f;

        if (textMesh != null)
        {
            int percent = Mathf.RoundToInt(condition);
            string status = percent >= 100 ? "Clean" : (percent <= 25 ? "Dirty" : "Used");

            textMesh.text = $"Filter: {percent}%\n({status})";
            textMesh.color = Color.Lerp(dirtyColor, cleanColor, t);
        }

        UpdateMaterialColor(t);
    }

    private void UpdateMaterialColor(float t)
    {
        if (filterRenderers == null) return;

        for (int i = 0; i < filterRenderers.Length; i++)
        {
            Renderer rend = filterRenderers[i];
            if (rend == null) continue;

            Material[] mats = rend.sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null) continue;

                Color targetClean = useInitialMaterialColorAsClean ? initialMatColors[i][m] : cleanMaterialColor;
                Color targetColor = Color.Lerp(dirtyMaterialColor, targetClean, t);

                rend.GetPropertyBlock(propBlock, m);

                if (mat.HasProperty(BaseColorId))
                {
                    propBlock.SetColor(BaseColorId, targetColor);
                }
                if (mat.HasProperty(ColorId))
                {
                    propBlock.SetColor(ColorId, targetColor);
                }

                rend.SetPropertyBlock(propBlock, m);
            }
        }
    }
}