using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using JetBrains.Annotations;
using UnityEngine;

[Serializable]
public class SavedStandData
{
    public string hierarchyPath;
    public bool isHatchOpen;
    public bool hasMountedExhaust;
    public int exhaustLevel;
    public bool hasFilter;
    public int filterLevel;
    public float filterCondition;
}

[Serializable]
public class SavedCarData
{
    public bool isCurrentJobCar;
    public String carPrefabName;
    public Vector3 carPosition;
    public Quaternion carRotation;
    public int carWaypointIndex;
    public bool carIsMoving;

    public int installedExhaustType;
    public bool hasFilter;
    public int installedFilterType;
    public float filterCondition;
    public int[] installedWheelTypes = new int[4];
}

[Serializable]
public class SaveData
{
    public int slotIndex;
    public string saveTimestamp;
    public int completedOrders;
    public int jobCounter;
    public int money;

    public Vector3 playerPosition;
    public Quaternion playerRotation;

    public bool hasActiveJob;
    public RepairJob activeJob;
    public List<RepairJob> availableJobs = new List<RepairJob>();

    public List<SavedCarData> cars = new List<SavedCarData>();
    public List<SavedStandData> exhaustStands = new List<SavedStandData>();
    public List<SavedEntityData> entities = new List<SavedEntityData>();
}

public static class SaveSystem
{
    public const int MaxSlots = 3;
    public static int CurrentSlot { get; set; } = 1;

    private static List<SavedEntityData> initialSceneEntitiesSnapshot;
    private static Dictionary<string, GameObject> cachedPrefabs;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        CurrentSlot = 1;
        initialSceneEntitiesSnapshot = null;
        cachedPrefabs = null;
    }

    public static int GetPickUpLayer()
    {
        int layer = LayerMask.NameToLayer("PickUpLayer");
        return layer >= 0 ? layer : 0;
    }

    private static string GetSlotPath(int slotIndex)
    {
        int clamped = Mathf.Clamp(slotIndex, 1, MaxSlots);
        return Path.Combine(Application.persistentDataPath, $"garage_save_{clamped}.json");
    }

    public static bool SlotExists(int slotIndex)
    {
        return File.Exists(GetSlotPath(slotIndex));
    }

    public static int GetMostRecentSlot()
    {
        int bestSlot = -1;
        DateTime latestTime = DateTime.MinValue;

        for (int slot = 1; slot <= MaxSlots; slot++)
        {
            string path = GetSlotPath(slot);
            if (!File.Exists(path)) continue;

            DateTime writeTime = File.GetLastWriteTime(path);
            if (writeTime > latestTime)
            {
                latestTime = writeTime;
                bestSlot = slot;
            }
        }

        return bestSlot;
    }

    public static int GetFirstEmptySlot()
    {
        for (int slot = 1; slot <= MaxSlots; slot++)
        {
            if (!SlotExists(slot))
            {
                return slot;
            }
        }
        return 1;
    }

    public static SaveData LoadSlotData(int slotIndex)
    {
        string path = GetSlotPath(slotIndex);
        if (!File.Exists(path)) return null;

        try
        {
            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Failed to read slot {slotIndex}: {e.Message}");
            return null;
        }
    }

    public static void DeleteSlot(int slotIndex)
    {
        string path = GetSlotPath(slotIndex);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public static void CaptureInitialSceneSnapshot()
    {
        if (initialSceneEntitiesSnapshot != null) return;

        initialSceneEntitiesSnapshot = new List<SavedEntityData>();
        SaveableEntity[] all = UnityEngine.Object.FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || !all[i].gameObject.scene.IsValid() || !all[i].isSceneObject) continue;
            if (all[i].transform.parent != null && all[i].transform.parent.GetComponentInParent<SaveableEntity>() != null) continue;

            initialSceneEntitiesSnapshot.Add(all[i].CaptureState(false, -1));
        }
    }

    private static int GetInitialSceneEntityLayer(string uniqueId)
    {
        if (initialSceneEntitiesSnapshot == null || string.IsNullOrEmpty(uniqueId)) return -1;

        for (int i = 0; i < initialSceneEntitiesSnapshot.Count; i++)
        {
            if (initialSceneEntitiesSnapshot[i].uniqueId == uniqueId)
            {
                return initialSceneEntitiesSnapshot[i].layer;
            }
        }
        return -1;
    }

    public static void RestoreInitialSceneSnapshot()
    {
        DestroyAllSpawnedEntities();

        if (initialSceneEntitiesSnapshot == null) return;

        PCJobManager jobManager = PCJobManager.Instance != null
            ? PCJobManager.Instance
            : UnityEngine.Object.FindFirstObjectByType<PCJobManager>(FindObjectsInactive.Include);

        GameObject player = FindPlayerObject();
        Dictionary<string, SaveableEntity> sceneMap = BuildSceneEntityMap();

        for (int i = 0; i < initialSceneEntitiesSnapshot.Count; i++)
        {
            SavedEntityData saved = initialSceneEntitiesSnapshot[i];
            if (sceneMap.TryGetValue(saved.uniqueId, out SaveableEntity entity))
            {
                entity.ApplyState(saved, jobManager);
                if (entity.GetComponent<Rigidbody>() != null)
                {
                    PrepareLoosePickupObject(entity.gameObject, player, saved.layer, saved.uniqueId);
                }
            }
            else if (!string.IsNullOrEmpty(saved.prefabName))
            {
                GameObject prefab = FindSpawnablePrefab(saved.prefabName, jobManager);
                if (prefab != null)
                {
                    GameObject restored = UnityEngine.Object.Instantiate(prefab, saved.position, saved.rotation);

                    if (!restored.TryGetComponent(out SaveableEntity restoredEntity))
                    {
                        restoredEntity = restored.AddComponent<SaveableEntity>();
                    }
                    restoredEntity.isSceneObject = true;
                    restoredEntity.uniqueId = saved.uniqueId;
                    restoredEntity.prefabName = prefab.name;
                    restoredEntity.ApplyState(saved, jobManager);

                    if (restored.GetComponent<Rigidbody>() != null)
                    {
                        PrepareLoosePickupObject(restored, player, saved.layer, saved.uniqueId);
                    }
                }
            }
        }
    }

    public static SaveData SaveGame(int slotIndex)
    {
        CaptureInitialSceneSnapshot();
        CurrentSlot = Mathf.Clamp(slotIndex, 1, MaxSlots);

        SaveData data = new SaveData
        {
            slotIndex = CurrentSlot,
            saveTimestamp = DateTime.Now.ToString("dd.MM.yyyy HH:mm")
        };

        ShopManager shopManager = UnityEngine.Object.FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        if(shopManager != null)
        {
            data.money = shopManager.playerMoney;
        }

        GameObject player = FindPlayerObject();
        if (player != null)
        {
            data.playerPosition = player.transform.position;
            data.playerRotation = player.transform.rotation;
        }

        PCJobManager jobManager = PCJobManager.Instance != null
            ? PCJobManager.Instance
            : UnityEngine.Object.FindFirstObjectByType<PCJobManager>(FindObjectsInactive.Include);

        GameObject activeCarObj = null;
        if (jobManager != null)
        {
            data.completedOrders = jobManager.GetCompletedOrdersCount();
            data.jobCounter = jobManager.GetJobCounter();
            data.hasActiveJob = jobManager.activeJob != null;
            data.activeJob = jobManager.activeJob;
            data.availableJobs = jobManager.GetAvailableJobsSnapshot();
            activeCarObj = jobManager.currentCar;
        }

        WaypointCar[] allCars = UnityEngine.Object.FindObjectsByType<WaypointCar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allCars.Length; i++)
        {
            if (allCars[i] == null || !allCars[i].gameObject.scene.IsValid()) continue;
            data.cars.Add(CaptureCarData(allCars[i], allCars[i].gameObject == activeCarObj));
        }

        ExhaustStand[] allStands = UnityEngine.Object.FindObjectsByType<ExhaustStand>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allStands.Length; i++)
        {
            if (allStands[i] == null || !allStands[i].gameObject.scene.IsValid()) continue;
            data.exhaustStands.Add(allStands[i].CaptureStandState(GetHierarchyPath(allStands[i].transform)));
        }

        PlayerInventory inv = UnityEngine.Object.FindFirstObjectByType<PlayerInventory>(FindObjectsInactive.Include);
        List<GameObject> inventoryItems = GetInventoryItemList(inv);
        SaveableEntity[] allEntities = UnityEngine.Object.FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < allEntities.Length; i++)
        {
            SaveableEntity entity = allEntities[i];
            if (entity == null || !entity.gameObject.scene.IsValid()) continue;

            if (entity.GetComponentInParent<CarPartSocket>() != null) continue;
            if (entity.GetComponentInParent<ExhaustStand>() != null) continue;
            if (entity.transform.parent != null && entity.transform.parent.GetComponentInParent<SaveableEntity>() != null) continue;

            int invSlot = FindInventorySlotIndex(entity.gameObject, inv, inventoryItems);
            bool isStoredInInventory = invSlot >= 0;
            data.entities.Add(entity.CaptureState(isStoredInInventory, invSlot));
        }

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetSlotPath(CurrentSlot), json);
        return data;
    }

    public static void ApplySaveToScene(SaveData data)
    {
        if (data == null) return;
        CaptureInitialSceneSnapshot();

        GameObject player = FindPlayerObject();
        ClearPlayerInventory(player);
        ClearAllCarsAndStands();
        DestroyAllSpawnedEntities();

        ShopManager shopManager = UnityEngine.Object.FindFirstObjectByType<ShopManager>(FindObjectsInactive.Include);
        if (shopManager != null)
        {
            shopManager.playerMoney = data.money;
            shopManager.UpdateMoneyUI();
        }

        SetPlayerTransform(data.playerPosition, data.playerRotation);

        PCJobManager jobManager = PCJobManager.Instance != null
            ? PCJobManager.Instance
            : UnityEngine.Object.FindFirstObjectByType<PCJobManager>(FindObjectsInactive.Include);

        if (jobManager != null)
        {
            jobManager.LoadFromSaveData(data);
        }

        ExhaustStand[] allStands = UnityEngine.Object.FindObjectsByType<ExhaustStand>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Dictionary<string, ExhaustStand> standMap = new Dictionary<string, ExhaustStand>();
        for (int i = 0; i < allStands.Length; i++)
        {
            if (allStands[i] != null && allStands[i].gameObject.scene.IsValid())
            {
                standMap[GetHierarchyPath(allStands[i].transform)] = allStands[i];
            }
        }

        if (data.exhaustStands != null)
        {
            for (int i = 0; i < data.exhaustStands.Count; i++)
            {
                SavedStandData standData = data.exhaustStands[i];
                if (standMap.TryGetValue(standData.hierarchyPath, out ExhaustStand stand))
                {
                    stand.RestoreStandState(standData, jobManager);
                }
            }
        }

        Dictionary<string, SaveableEntity> sceneEntityMap = BuildSceneEntityMap();
        HashSet<string> savedSceneIds = new HashSet<string>();
        PlayerInventory inv = UnityEngine.Object.FindFirstObjectByType<PlayerInventory>(FindObjectsInactive.Include);
        playerPickup pickup = UnityEngine.Object.FindFirstObjectByType<playerPickup>(FindObjectsInactive.Include);

        if (data.entities != null)
        {
            for (int i = 0; i < data.entities.Count; i++)
            {
                SavedEntityData entityData = data.entities[i];

                if (entityData.isSceneObject)
                {
                    savedSceneIds.Add(entityData.uniqueId);

                    if (sceneEntityMap.TryGetValue(entityData.uniqueId, out SaveableEntity sceneEntity))
                    {
                        sceneEntity.ApplyState(entityData, jobManager);
                        if (entityData.isInInventory)
                        {
                            GiveItemToPlayerInventory(sceneEntity.gameObject, player, inv, pickup, entityData.inventorySlotIndex, entityData.layer, entityData.uniqueId);
                        }
                        else if (sceneEntity.GetComponent<Rigidbody>() != null)
                        {
                            PrepareLoosePickupObject(sceneEntity.gameObject, player, entityData.layer, entityData.uniqueId);
                        }
                    }
                    else if (!string.IsNullOrEmpty(entityData.prefabName))
                    {
                        GameObject prefab = FindSpawnablePrefab(entityData.prefabName, jobManager);
                        if (prefab != null)
                        {
                            GameObject respawnedSceneObj = UnityEngine.Object.Instantiate(prefab, entityData.position, entityData.rotation);
                            if (!respawnedSceneObj.TryGetComponent(out SaveableEntity respawnedEntity))
                            {
                                respawnedEntity = respawnedSceneObj.AddComponent<SaveableEntity>();
                            }
                            respawnedEntity.isSceneObject = true;
                            respawnedEntity.uniqueId = entityData.uniqueId;
                            respawnedEntity.prefabName = prefab.name;
                            respawnedEntity.ApplyState(entityData, jobManager);

                            if (entityData.isInInventory)
                            {
                                GiveItemToPlayerInventory(respawnedSceneObj, player, inv, pickup, entityData.inventorySlotIndex, entityData.layer, entityData.uniqueId);
                            }
                            else if (respawnedSceneObj.GetComponent<Rigidbody>() != null)
                            {
                                PrepareLoosePickupObject(respawnedSceneObj, player, entityData.layer, entityData.uniqueId);
                            }
                        }
                    }
                }
                else
                {
                    GameObject prefab = FindSpawnablePrefab(entityData.prefabName, jobManager);
                    if (prefab == null)
                    {
                        Debug.LogWarning($"[SaveSystem] Could not find prefab '{entityData.prefabName}'.");
                        continue;
                    }

                    GameObject spawned = UnityEngine.Object.Instantiate(prefab, entityData.position, entityData.rotation);
                    if (!spawned.TryGetComponent(out SaveableEntity spawnedEntity))
                    {
                        spawnedEntity = spawned.AddComponent<SaveableEntity>();
                    }
                    spawnedEntity.isSceneObject = false;
                    spawnedEntity.prefabName = prefab.name;
                    spawnedEntity.ApplyState(entityData, jobManager);

                    if (entityData.isInInventory)
                    {
                        GiveItemToPlayerInventory(spawned, player, inv, pickup, entityData.inventorySlotIndex, entityData.layer, null);
                    }
                    else
                    {
                        PrepareLoosePickupObject(spawned, player, entityData.layer, null);
                    }
                }
            }
        }

        if (initialSceneEntitiesSnapshot != null)
        {
            for (int i = 0; i < initialSceneEntitiesSnapshot.Count; i++)
            {
                SavedEntityData initial = initialSceneEntitiesSnapshot[i];
                if (!savedSceneIds.Contains(initial.uniqueId) && sceneEntityMap.TryGetValue(initial.uniqueId, out SaveableEntity leftover))
                {
                    leftover.gameObject.SetActive(false);
                }
            }
        }

        if (jobManager != null && jobManager.activeJob != null && jobManager.currentCar != null)
        {
            jobManager.RefreshJobStatus();
        }
    }

    public static void ClearAllCarsAndLooseParts()
    {
        ClearAllCarsAndStands();
        DestroyAllSpawnedEntities();
    }

    private static void ClearAllCarsAndStands()
    {
        WaypointCar[] existingCars = UnityEngine.Object.FindObjectsByType<WaypointCar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < existingCars.Length; i++)
        {
            if (existingCars[i] != null && existingCars[i].gameObject.scene.IsValid())
            {
                existingCars[i].gameObject.SetActive(false);
                existingCars[i].transform.SetParent(null);
                UnityEngine.Object.Destroy(existingCars[i].gameObject);
            }
        }

        ExhaustStand[] allStands = UnityEngine.Object.FindObjectsByType<ExhaustStand>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allStands.Length; i++)
        {
            if (allStands[i] != null && allStands[i].gameObject.scene.IsValid())
            {
                allStands[i].ClearStand();
            }
        }
    }

    private static void DestroyAllSpawnedEntities()
    {
        SaveableEntity[] all = UnityEngine.Object.FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.scene.IsValid() && !all[i].isSceneObject)
            {
                all[i].gameObject.SetActive(false);
                all[i].transform.SetParent(null);
                UnityEngine.Object.Destroy(all[i].gameObject);
            }
        }

        PartLevel[] strayParts = UnityEngine.Object.FindObjectsByType<PartLevel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < strayParts.Length; i++)
        {
            if (strayParts[i] == null || !strayParts[i].gameObject.scene.IsValid()) continue;
            SaveableEntity se = strayParts[i].GetComponentInParent<SaveableEntity>();
            if (se != null && se.isSceneObject) continue;

            strayParts[i].gameObject.SetActive(false);
            strayParts[i].transform.SetParent(null);
            UnityEngine.Object.Destroy(strayParts[i].gameObject);
        }
    }

    private static Dictionary<string, SaveableEntity> BuildSceneEntityMap()
    {
        Dictionary<string, SaveableEntity> map = new Dictionary<string, SaveableEntity>();
        SaveableEntity[] all = UnityEngine.Object.FindObjectsByType<SaveableEntity>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].gameObject.scene.IsValid() && all[i].isSceneObject && !string.IsNullOrEmpty(all[i].uniqueId))
            {
                map[all[i].uniqueId] = all[i];
            }
        }
        return map;
    }

    public static GameObject FindSpawnablePrefab(string prefabName, PCJobManager jobManager)
    {
        if (string.IsNullOrEmpty(prefabName)) return null;

        string cleanTarget = prefabName.Replace("(Clone)", string.Empty).Trim();

        if (cachedPrefabs == null)
        {
            cachedPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
            SaveableEntity[] resourceEntities = Resources.LoadAll<SaveableEntity>(string.Empty);
            for (int i = 0; i < resourceEntities.Length; i++)
            {
                if (resourceEntities[i] != null && !cachedPrefabs.ContainsKey(resourceEntities[i].gameObject.name))
                {
                    cachedPrefabs[resourceEntities[i].gameObject.name] = resourceEntities[i].gameObject;
                }
            }

#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Prefab");
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject prefabAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefabAsset != null && prefabAsset.GetComponent<SaveableEntity>() != null && !cachedPrefabs.ContainsKey(prefabAsset.name))
                {
                    cachedPrefabs[prefabAsset.name] = prefabAsset;
                }
            }
#endif
        }

        if (cachedPrefabs.TryGetValue(cleanTarget, out GameObject found))
        {
            return found;
        }

        if (jobManager != null)
        {
            GameObject fromJobManager = jobManager.FindPrefabByName(cleanTarget);
            if (fromJobManager != null)
            {
                cachedPrefabs[cleanTarget] = fromJobManager;
                return fromJobManager;
            }
        }

        return null;
    }

    private static List<GameObject> GetInventoryItemList(PlayerInventory inv)
    {
        List<GameObject> result = new List<GameObject>();
        if (inv == null) return result;

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        FieldInfo[] fields = inv.GetType().GetFields(flags);
        for (int i = 0; i < fields.Length; i++)
        {
            if (fields[i].FieldType == typeof(GameObject[]))
            {
                GameObject[] arr = fields[i].GetValue(inv) as GameObject[];
                if (arr != null)
                {
                    for (int j = 0; j < arr.Length; j++)
                    {
                        result.Add(arr[j]);
                    }
                    return result;
                }
            }
            else if (fields[i].FieldType == typeof(List<GameObject>))
            {
                List<GameObject> list = fields[i].GetValue(inv) as List<GameObject>;
                if (list != null)
                {
                    result.AddRange(list);
                    return result;
                }
            }
        }

        return result;
    }

    private static int FindInventorySlotIndex(GameObject obj, PlayerInventory inv, List<GameObject> inventoryItems)
    {
        if (obj == null || inv == null) return -1;

        for (int i = 0; i < inventoryItems.Count; i++)
        {
            if (inventoryItems[i] == obj) return i;
        }

        if (inv.GetCurrentItem() == obj) return 0;
        if (inv.IsItemStored(obj)) return 0;
        if (inv.holdParent != null && obj.transform.IsChildOf(inv.holdParent)) return 0;

        return -1;
    }

    public static void ClearPlayerInventory(GameObject player)
    {
        PlayerInventory inv = UnityEngine.Object.FindFirstObjectByType<PlayerInventory>(FindObjectsInactive.Include);
        if (inv == null) return;

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo selectMethod = inv.GetType().GetMethod("SelectSlot", flags);

        for (int i = 0; i < 8; i++)
        {
            if (selectMethod != null)
            {
                try { selectMethod.Invoke(inv, new object[] { i }); } catch { }
            }

            if (inv.RemoveCurrentItem(out GameObject heldItem, out _, out _) && heldItem != null)
            {
                heldItem.SetActive(false);
                heldItem.transform.SetParent(null);
                UnityEngine.Object.Destroy(heldItem);
            }
        }

        List<GameObject> remaining = GetInventoryItemList(inv);
        for (int i = 0; i < remaining.Count; i++)
        {
            if (remaining[i] != null)
            {
                remaining[i].SetActive(false);
                remaining[i].transform.SetParent(null);
                UnityEngine.Object.Destroy(remaining[i]);
            }
        }

        if (inv.holdParent != null)
        {
            for (int i = inv.holdParent.childCount - 1; i >= 0; i--)
            {
                Transform child = inv.holdParent.GetChild(i);
                if (child != null)
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }
    }

    private static int ResolvePickupLayer(int savedLayer, string sceneUniqueId)
    {
        if (savedLayer > 0 && savedLayer != 2)
        {
            return savedLayer;
        }

        if (!string.IsNullOrEmpty(sceneUniqueId))
        {
            int initialLayer = GetInitialSceneEntityLayer(sceneUniqueId);
            if (initialLayer > 0 && initialLayer != 2)
            {
                return initialLayer;
            }
        }

        return GetPickUpLayer();
    }

    private static void PrepareLoosePickupObject(GameObject obj, GameObject player, int savedLayer = -1, string sceneUniqueId = null)
    {
        if (obj == null) return;

        obj.transform.SetParent(null);
        obj.SetActive(true);
        SetLayerRecursive(obj, ResolvePickupLayer(savedLayer, sceneUniqueId));

        Collider[] objCols = obj.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < objCols.Length; i++)
        {
            if (objCols[i] != null)
            {
                objCols[i].enabled = true;
            }
        }

        if (obj.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (player != null)
        {
            Collider[] playerCols = player.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < objCols.Length; i++)
            {
                if (objCols[i] == null) continue;
                for (int p = 0; p < playerCols.Length; p++)
                {
                    if (playerCols[p] != null)
                    {
                        Physics.IgnoreCollision(objCols[i], playerCols[p], false);
                    }
                }
            }
        }
    }

    private static void GiveItemToPlayerInventory(GameObject obj, GameObject player, PlayerInventory inv, playerPickup pickup, int slotIndex, int savedLayer = -1, string sceneUniqueId = null)
    {
        if (obj == null) return;

        PrepareLoosePickupObject(obj, player, savedLayer, sceneUniqueId);

        if (inv != null)
        {
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo selectMethod = inv.GetType().GetMethod("SelectSlot", flags);
            if (selectMethod != null && slotIndex >= 0)
            {
                try { selectMethod.Invoke(inv, new object[] { slotIndex }); } catch { }
            }

            if (inv.holdParent != null)
            {
                obj.transform.SetPositionAndRotation(inv.holdParent.position, inv.holdParent.rotation);
            }
        }

        if (pickup != null && pickup.PickUpObject(obj))
        {
            return;
        }

        if (inv == null) return;

        Collider[] colliders = obj.GetComponentsInChildren<Collider>(true);
        if (player != null)
        {
            Collider[] playerColliders = player.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] == null) continue;
                for (int p = 0; p < playerColliders.Length; p++)
                {
                    if (playerColliders[p] != null)
                    {
                        Physics.IgnoreCollision(colliders[i], playerColliders[p], true);
                    }
                }
            }
        }

        if (!obj.TryGetComponent(out Rigidbody rb))
        {
            rb = obj.AddComponent<Rigidbody>();
        }

        rb.isKinematic = false;
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.linearDamping = 10f;
        rb.angularDamping = 5f;

        inv.StoreInCurrentSlot(obj, rb, colliders);
    }

    public static void SetLayerRecursive(GameObject obj, int layer)
    {
        if (obj == null) return;
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }

    public static void SetPlayerTransform(Vector3 position, Quaternion rotation)
    {
        GameObject player = FindPlayerObject();
        if (player == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        bool hadCC = cc != null && cc.enabled;
        if (hadCC) cc.enabled = false;

        if (player.TryGetComponent(out Rigidbody rb))
        {
            bool prevKinematic = rb.isKinematic;
            rb.isKinematic = true;
            player.transform.SetPositionAndRotation(position, rotation);
            rb.isKinematic = prevKinematic;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            player.transform.SetPositionAndRotation(position, rotation);
        }

        if (hadCC) cc.enabled = true;
    }

    private static SavedCarData CaptureCarData(WaypointCar wpCar, bool isActiveJobCar)
    {
        GameObject car = wpCar.gameObject;
        SavedCarData carData = new SavedCarData
        {
            isCurrentJobCar = isActiveJobCar,
            carPosition = car.transform.position,
            carRotation = car.transform.rotation,
            carWaypointIndex = wpCar.currentPoint,
            carIsMoving = wpCar.isMoving,
            installedWheelTypes = new int[4]
        };

        CarPartSocket[] sockets = car.GetComponentsInChildren<CarPartSocket>(true);
        List<CarPartSocket> tireSockets = new List<CarPartSocket>();
        CarPartSocket exhaustSocket = null;

        for (int i = 0; i < sockets.Length; i++)
        {
            if (sockets[i].socketType == PartType.Exhaust && exhaustSocket == null)
                exhaustSocket = sockets[i];
            else if (sockets[i].socketType == PartType.Tire)
                tireSockets.Add(sockets[i]);
        }

        tireSockets.Sort((a, b) => CompareNatural(a.name, b.name));

        if (exhaustSocket != null && exhaustSocket.currentInstalledPart != null)
        {
            GameObject exhaustObj = exhaustSocket.currentInstalledPart;
            carData.installedExhaustType = ReadPartLevel(exhaustObj, 1);

            FilterCondition filterCond = exhaustObj.GetComponentInChildren<FilterCondition>(true);
            if (filterCond != null)
            {
                carData.hasFilter = true;
                carData.installedFilterType = ReadPartLevel(filterCond.gameObject, 1);
                carData.filterCondition = filterCond.condition;
            }
        }

        for (int i = 0; i < tireSockets.Count && i < 4; i++)
        {
            if (tireSockets[i].currentInstalledPart != null)
            {
                carData.installedWheelTypes[i] = ReadPartLevel(tireSockets[i].currentInstalledPart, 1);
            }
        }

        return carData;
    }

    public static int ReadPartLevel(GameObject obj, int fallback)
    {
        if (obj == null) return fallback;

        PartLevel partLevel = obj.GetComponent<PartLevel>();
        if (partLevel != null && partLevel.level > 0) return partLevel.level;

        string cleanName = obj.name.Replace("(Clone)", string.Empty).Trim();
        MatchCollection matches = Regex.Matches(cleanName, "[1-3]");
        if (matches.Count > 0 && int.TryParse(matches[matches.Count - 1].Value, out int parsed))
        {
            return parsed;
        }

        return fallback;
    }

    public static string GetHierarchyPath(Transform t)
    {
        if (t == null) return string.Empty;
        string path = $"{t.name}[{t.GetSiblingIndex()}]";
        while (t.parent != null)
        {
            t = t.parent;
            path = $"{t.name}[{t.GetSiblingIndex()}]/{path}";
        }
        return path;
    }

    private static GameObject FindPlayerObject()
    {
        try
        {
            GameObject tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null) return tagged;
        }
        catch (UnityException) { }

        PlayerMovement pm = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        return pm != null ? pm.gameObject : null;
    }

    private static int CompareNatural(string a, string b)
    {
        string[] partsA = Regex.Split(a, "([0-9]+)");
        string[] partsB = Regex.Split(b, "([0-9]+)");

        int len = Mathf.Min(partsA.Length, partsB.Length);
        for (int i = 0; i < len; i++)
        {
            if (partsA[i] == partsB[i]) continue;
            if (int.TryParse(partsA[i], out int numA) && int.TryParse(partsB[i], out int numB))
                return numA.CompareTo(numB);
            return string.Compare(partsA[i], partsB[i], StringComparison.OrdinalIgnoreCase);
        }
        return partsA.Length.CompareTo(partsB.Length);
    }
}