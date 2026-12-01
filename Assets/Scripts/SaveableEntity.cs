using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

[Serializable]
public class SavedFieldData
{
    public string componentType;
    public string fieldName;
    public string fieldType;
    public string serializedValue;
}

[Serializable]
public class SavedEntityData
{
    public string uniqueId;
    public bool isSceneObject;
    public string prefabName;

    public bool isActive;
    public bool isInInventory;
    public int inventorySlotIndex;
    public int partLevel;
    public int layer;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 localScale;

    public bool hasNestedFilter;
    public string nestedFilterPrefabName;
    public int nestedFilterLevel;
    public float nestedFilterCondition;

    public List<SavedFieldData> fields = new List<SavedFieldData>();
}

public class SaveableEntity : MonoBehaviour
{
    [Header("Auto Configuring Identity")]
    public string uniqueId;
    public bool isSceneObject;
    public string prefabName;

    [Header("What To Save")]
    public bool saveTransform = true;
    public bool saveActiveState = true;
    public bool saveScriptVariables = true;
    public bool saveAnimatorBools = true;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;

        bool isPrefabAsset = UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject);
        bool inPrefabStage = UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null;
        bool inValidScene = gameObject.scene.IsValid() && !isPrefabAsset && !inPrefabStage;

        isSceneObject = inValidScene;

        if (!inValidScene)
        {
            uniqueId = string.Empty;
            prefabName = gameObject.name;
            return;
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            prefabName = gameObject.name.Replace("(Clone)", string.Empty).Trim();
        }

        if (string.IsNullOrEmpty(uniqueId) || IsDuplicateIdInScene(uniqueId))
        {
            uniqueId = Guid.NewGuid().ToString("N");
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }

    private bool IsDuplicateIdInScene(string idToCheck)
    {
        SaveableEntity[] all = FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i] != this && all[i].gameObject.scene.IsValid() && all[i].uniqueId == idToCheck)
            {
                return true;
            }
        }
        return false;
    }
#endif

    private void Awake()
    {
        if (gameObject.name.Contains("(Clone)"))
        {
            isSceneObject = false;
        }

        if (string.IsNullOrEmpty(prefabName))
        {
            prefabName = gameObject.name.Replace("(Clone)", string.Empty).Trim();
        }

        if (isSceneObject && string.IsNullOrEmpty(uniqueId))
        {
            uniqueId = SaveSystem.GetHierarchyPath(transform);
        }
    }

    public SavedEntityData CaptureState(bool inInventory, int slotIndex = -1)
    {
        int capturedLayer = gameObject.layer == 2 ? SaveSystem.GetPickUpLayer() : gameObject.layer;

        SavedEntityData data = new SavedEntityData
        {
            uniqueId = uniqueId,
            isSceneObject = isSceneObject,
            prefabName = !string.IsNullOrEmpty(prefabName)
                ? prefabName
                : gameObject.name.Replace("(Clone)", string.Empty).Trim(),
            isActive = gameObject.activeSelf,
            isInInventory = inInventory,
            inventorySlotIndex = slotIndex,
            partLevel = SaveSystem.ReadPartLevel(gameObject, 0),
            layer = capturedLayer,
            position = transform.position,
            rotation = transform.rotation,
            localScale = transform.localScale
        };

        FilterCondition childFilter = GetComponentInChildren<FilterCondition>(true);
        if (childFilter != null && childFilter.gameObject != gameObject)
        {
            data.hasNestedFilter = true;
            data.nestedFilterCondition = childFilter.condition;
            data.nestedFilterLevel = SaveSystem.ReadPartLevel(childFilter.gameObject, 1);

            SaveableEntity filterEntity = childFilter.GetComponent<SaveableEntity>();
            data.nestedFilterPrefabName = (filterEntity != null && !string.IsNullOrEmpty(filterEntity.prefabName))
                ? filterEntity.prefabName
                : childFilter.gameObject.name.Replace("(Clone)", string.Empty).Trim();
        }

        if (saveScriptVariables)
        {
            CaptureComponentVariables(data.fields);
        }

        if (saveAnimatorBools)
        {
            CaptureAnimatorParameters(data.fields);
        }

        return data;
    }

    public void ApplyState(SavedEntityData data, PCJobManager jobManager = null)
    {
        if (data == null) return;

        if (data.layer > 0 && data.layer != 2)
        {
            SaveSystem.SetLayerRecursive(gameObject, data.layer);
        }

        if (data.partLevel > 0)
        {
            if (!TryGetComponent(out PartLevel pl))
            {
                pl = gameObject.AddComponent<PartLevel>();
            }
            pl.level = data.partLevel;
        }

        if (saveActiveState)
        {
            gameObject.SetActive(data.isActive);
        }

        if (saveTransform && !data.isInInventory)
        {
            CharacterController cc = GetComponent<CharacterController>();
            bool hadCC = cc != null && cc.enabled;
            if (hadCC) cc.enabled = false;

            if (TryGetComponent(out Rigidbody rb))
            {
                bool wasKinematic = rb.isKinematic;
                rb.isKinematic = true;
                transform.SetPositionAndRotation(data.position, data.rotation);
                rb.isKinematic = wasKinematic;
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }
            else
            {
                transform.SetPositionAndRotation(data.position, data.rotation);
            }

            transform.localScale = data.localScale;
            if (hadCC) cc.enabled = true;
        }

        FilterCondition existingChildFilter = GetComponentInChildren<FilterCondition>(true);
        Transform filterParent = transform;
        Vector3 filterLocalPos = new Vector3(0f, 0.1f, -0.035f);
        Quaternion filterLocalRot = Quaternion.identity;

        if (existingChildFilter != null && existingChildFilter.gameObject != gameObject)
        {
            filterParent = existingChildFilter.transform.parent;
            filterLocalPos = existingChildFilter.transform.localPosition;
            filterLocalRot = existingChildFilter.transform.localRotation;

            GameObject oldFilter = existingChildFilter.gameObject;
            oldFilter.transform.SetParent(null);
            Destroy(oldFilter);
        }

        if (data.hasNestedFilter)
        {
            GameObject filterPrefab = SaveSystem.FindSpawnablePrefab(data.nestedFilterPrefabName, jobManager);
            GameObject spawnedFilter = null;

            if (filterPrefab != null)
            {
                spawnedFilter = Instantiate(filterPrefab, filterParent);
            }
            else if (jobManager != null)
            {
                spawnedFilter = jobManager.SpawnPartByLevel(false, true, false, Mathf.Max(1, data.nestedFilterLevel), Vector3.zero, Quaternion.identity);
                if (spawnedFilter != null)
                {
                    spawnedFilter.transform.SetParent(filterParent);
                }
            }

            if (spawnedFilter != null)
            {
                spawnedFilter.transform.localPosition = filterLocalPos;
                spawnedFilter.transform.localRotation = filterLocalRot;

                int pickupLayer = SaveSystem.GetPickUpLayer();
                if (pickupLayer > 0)
                {
                    SaveSystem.SetLayerRecursive(spawnedFilter, pickupLayer);
                }

                if (data.nestedFilterLevel > 0)
                {
                    if (!spawnedFilter.TryGetComponent(out PartLevel fpl))
                    {
                        fpl = spawnedFilter.AddComponent<PartLevel>();
                    }
                    fpl.level = data.nestedFilterLevel;
                }

                if (spawnedFilter.TryGetComponent(out FilterCondition newFc))
                {
                    newFc.SetCondition(data.nestedFilterCondition);
                }
            }
        }

        if (saveScriptVariables)
        {
            ApplyComponentVariables(data.fields);
        }

        if (saveAnimatorBools)
        {
            ApplyAnimatorParameters(data.fields);
        }
    }

    private void CaptureComponentVariables(List<SavedFieldData> targetList)
    {
        MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        for (int s = 0; s < scripts.Length; s++)
        {
            MonoBehaviour mb = scripts[s];
            if (mb == null || mb is SaveableEntity) continue;

            string typeName = mb.GetType().Name;
            FieldInfo[] fields = mb.GetType().GetFields(flags);

            for (int f = 0; f < fields.Length; f++)
            {
                FieldInfo field = fields[f];
                if (field.IsInitOnly || field.IsLiteral) continue;

                Type ft = field.FieldType;
                if (ft != typeof(bool) && ft != typeof(int) && ft != typeof(float) && ft != typeof(string) && !ft.IsEnum)
                    continue;

                object rawVal = field.GetValue(mb);
                string strVal = rawVal != null ? Convert.ToString(rawVal, CultureInfo.InvariantCulture) : string.Empty;

                targetList.Add(new SavedFieldData
                {
                    componentType = typeName,
                    fieldName = field.Name,
                    fieldType = ft.IsEnum ? "Enum" : ft.Name,
                    serializedValue = strVal
                });
            }
        }
    }

    private void ApplyComponentVariables(List<SavedFieldData> sourceList)
    {
        if (sourceList == null || sourceList.Count == 0) return;

        MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        for (int i = 0; i < sourceList.Count; i++)
        {
            SavedFieldData entry = sourceList[i];
            if (entry.componentType == "Animator") continue;

            for (int s = 0; s < scripts.Length; s++)
            {
                MonoBehaviour mb = scripts[s];
                if (mb == null || mb.GetType().Name != entry.componentType) continue;

                FieldInfo field = mb.GetType().GetField(entry.fieldName, flags);
                if (field == null) continue;

                try
                {
                    if (field.FieldType == typeof(bool) && bool.TryParse(entry.serializedValue, out bool bVal))
                    {
                        field.SetValue(mb, bVal);
                    }
                    else if (field.FieldType == typeof(int) && int.TryParse(entry.serializedValue, out int iVal))
                    {
                        field.SetValue(mb, iVal);
                    }
                    else if (field.FieldType == typeof(float) &&
                             float.TryParse(entry.serializedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float fVal))
                    {
                        field.SetValue(mb, fVal);
                    }
                    else if (field.FieldType == typeof(string))
                    {
                        field.SetValue(mb, entry.serializedValue);
                    }
                    else if (field.FieldType.IsEnum && !string.IsNullOrEmpty(entry.serializedValue))
                    {
                        field.SetValue(mb, Enum.Parse(field.FieldType, entry.serializedValue));
                    }
                }
                catch { }
            }
        }
    }

    private void CaptureAnimatorParameters(List<SavedFieldData> targetList)
    {
        Animator anim = GetComponentInChildren<Animator>(true);
        if (anim == null) return;

        foreach (AnimatorControllerParameter param in anim.parameters)
        {
            if (param.type == AnimatorControllerParameterType.Bool)
            {
                targetList.Add(new SavedFieldData
                {
                    componentType = "Animator",
                    fieldName = param.name,
                    fieldType = "Boolean",
                    serializedValue = anim.GetBool(param.name).ToString()
                });
            }
        }
    }

    private void ApplyAnimatorParameters(List<SavedFieldData> sourceList)
    {
        if (sourceList == null) return;

        Animator anim = GetComponentInChildren<Animator>(true);
        if (anim == null) return;

        for (int i = 0; i < sourceList.Count; i++)
        {
            SavedFieldData entry = sourceList[i];
            if (entry.componentType != "Animator") continue;

            if (bool.TryParse(entry.serializedValue, out bool bVal))
            {
                anim.SetBool(entry.fieldName, bVal);
            }
        }
    }
}