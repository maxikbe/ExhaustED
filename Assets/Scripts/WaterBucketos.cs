using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WaterBucketos : MonoBehaviour
{
    [Header("Water Visual")]
    [SerializeField] private Transform waterMesh;
    [SerializeField] private string waterTag = "Water";
    [SerializeField] private float emptyLocalY = 0.02f;
    [SerializeField] private float fullLocalY = 0.28f;

    [Header("Pour Settings")]
    [SerializeField] private Key pourKey = Key.R;
    [SerializeField] private float pourDuration = 3f;
    [SerializeField] private Vector3 pourTiltOffset = new Vector3(80f, 0f, 0f);
    [SerializeField] private float tiltSpeed = 6f;
    [SerializeField] private Transform pourStream;

    [Header("Filter Cleaning")]
    [SerializeField] private float cleanRate = 40f;
    [SerializeField] private float pourRange = 2.5f;
    [SerializeField] private float splashRadius = 0.25f;
    [SerializeField] private bool requireCleaningPad = true;

    [Range(0f, 1f)]
    public float fillProgress = 0f;

    private Rigidbody rb;
    private Camera mainCam;
    private float tiltProgress = 0f;
    private Vector3 fullStreamScale = Vector3.one;
    private readonly HashSet<FilterCondition> cleanedThisFrame = new HashSet<FilterCondition>();

    public bool IsFull => fillProgress >= 1f;
    public bool IsEmpty => fillProgress <= 0.001f;

    public bool IsHeld
    {
        get
        {
            if (rb == null) TryGetComponent(out rb);
            return rb != null && !rb.useGravity && !rb.isKinematic && gameObject.activeInHierarchy;
        }
    }

    public bool IsPouring => IsHeld && tiltProgress >= 0.6f && !IsEmpty;

    private void Awake()
    {
        TryGetComponent(out rb);
        mainCam = Camera.main;

        if (waterMesh == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child != transform && child.CompareTag(waterTag))
                {
                    waterMesh = child;
                    break;
                }
            }
        }

        if (pourStream != null)
        {
            fullStreamScale = pourStream.localScale;
            pourStream.localScale = Vector3.zero;
            pourStream.gameObject.SetActive(false);
        }

        UpdateVisual();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        bool holdingPour = IsHeld && keyboard != null && keyboard[pourKey].isPressed;

        float targetTilt = holdingPour ? 1f : 0f;
        tiltProgress = Mathf.MoveTowards(tiltProgress, targetTilt, tiltSpeed * Time.deltaTime);

        if (IsPouring)
        {
            UseWater(Time.deltaTime / Mathf.Max(0.1f, pourDuration));
            PourWaterOntoFilter();
        }

        UpdatePourStream();
    }

    private void LateUpdate()
    {
        if (!IsHeld || tiltProgress <= 0.001f) return;

        if (mainCam == null) mainCam = Camera.main;
        Quaternion baseRot = mainCam != null
            ? Quaternion.Euler(0f, mainCam.transform.eulerAngles.y, 0f)
            : transform.rotation;

        Quaternion tiltRot = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(pourTiltOffset), tiltProgress);
        transform.rotation = baseRot * tiltRot;
    }

    private void PourWaterOntoFilter()
    {
        Vector3 origin = pourStream != null
            ? pourStream.position
            : transform.position + transform.forward * 0.2f;

        Vector3 rayStart = origin + Vector3.up * 0.15f;
        RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, pourRange + 0.15f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Vector3 splashPoint = origin + Vector3.down * Mathf.Min(1f, pourRange);
        foreach (var hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
                continue;

            splashPoint = hit.point;
            break;
        }

        cleanedThisFrame.Clear();
        Collider[] nearby = Physics.OverlapSphere(splashPoint, splashRadius, ~0, QueryTriggerInteraction.Collide);

        for (int i = 0; i < nearby.Length; i++)
        {
            FilterCondition filter = nearby[i].GetComponentInParent<FilterCondition>();
            if (filter == null || !cleanedThisFrame.Add(filter))
                continue;

            if (requireCleaningPad && !filter.IsOnCleaningPad)
                continue;

            filter.Clean(cleanRate * Time.deltaTime);
        }
    }

    private void UpdatePourStream()
    {
        if (pourStream == null) return;

        bool active = IsPouring;
        if (pourStream.gameObject.activeSelf != active)
        {
            pourStream.gameObject.SetActive(active);
        }

        if (active)
        {
            pourStream.localScale = fullStreamScale;
        }
    }

    public void AddWater(float amount)
    {
        SetFill(fillProgress + amount);
    }

    public void UseWater(float amount)
    {
        SetFill(fillProgress - amount);
    }

    public void Empty()
    {
        SetFill(0f);
    }

    public void SetFill(float value)
    {
        fillProgress = Mathf.Clamp01(value);
        UpdateVisual();
    }

    public void UpdateVisual()
    {
        if (waterMesh == null) return;

        bool hasWater = !IsEmpty;
        if (waterMesh.gameObject.activeSelf != hasWater)
            waterMesh.gameObject.SetActive(hasWater);

        Vector3 pos = waterMesh.localPosition;
        pos.y = Mathf.Lerp(emptyLocalY, fullLocalY, fillProgress);
        waterMesh.localPosition = pos;
    }
}