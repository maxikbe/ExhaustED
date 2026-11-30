using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PCJobManager : MonoBehaviour
{
    public static PCJobManager Instance { get; private set; }
    [Header("UI References")]
    [SerializeField] private Transform jobListContainer;
    [SerializeField] private JobUIItem jobItemPrefab;
    [SerializeField] private TextMeshProUGUI textList;
    [SerializeField] private Button finishJobButton;

    [Header("Car Spawning")]
    [SerializeField] private GameObject[] carPrefabs;
    [SerializeField] private Transform carSpawnPoint;

    [Header("Part Prefabs")]
    [SerializeField] private GameObject[] exhaustPrefabs;
    [SerializeField] private GameObject[] filterPrefabs;
    [SerializeField] private GameObject[] wheelPrefabs;

    [Header("Job Generation Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float noFilterChance = 0.35f;
    [SerializeField] private string filterTag = "Filter";

    [Header("Job Name")]
    [SerializeField] private string[] customerNames = { "Martin", "Karel", "Petr", "Jakub", "Lukas", "Ondrej", "Tomas" };
    [SerializeField] private bool createOneJobOnStart = true;

    [Header("Status Colors")]
    [SerializeField] private string pendingHexColor = "#FFA54F";
    [SerializeField] private string completedHexColor = "#38E54D";

    [Header("Current Active Job")]
    public RepairJob activeJob;
    public GameObject currentCar;
    public bool isCarRepaired;

    private readonly List<RepairJob> availableJobs = new List<RepairJob>();
    private readonly List<CarPartSocket> tireSocketsBuffer = new List<CarPartSocket>();
    private readonly List<GameObject> validCarPrefabsBuffer = new List<GameObject>();
    private int jobCounter = 0;
    private int completedOrdersCount = 0;

    private class JobTimerRunner : MonoBehaviour { }

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        Instance = this;
        if (activeJob != null && currentCar != null)
        {
            RefreshJobStatus();
        }
    }

    private void Start()
    {
        if (textList != null)
        {
            textList.richText = true;
        }

        if (finishJobButton != null)
        {
            finishJobButton.onClick.RemoveListener(FinishJob);
            finishJobButton.onClick.AddListener(FinishJob);
            finishJobButton.interactable = false;
        }

        if (createOneJobOnStart && availableJobs.Count == 0 && activeJob == null)
        {
            CreateAJob();
        }
    }

    private void Update()
    {
        if (activeJob == null || currentCar == null)
        {
            isCarRepaired = false;
            if (finishJobButton != null) finishJobButton.interactable = false;
            return;
        }

        RefreshJobStatus();
    }

    public static void NotifyCarStateChanged()
    {
        if (Instance == null)
        {
            Instance = FindFirstObjectByType<PCJobManager>(FindObjectsInactive.Include);
        }

        if (Instance != null)
        {
            Instance.RefreshJobStatus();
        }
    }

    public RepairJob CreateAJob()
    {
        jobCounter++;

        string customer = (customerNames != null && customerNames.Length > 0)
            ? customerNames[UnityEngine.Random.Range(0, customerNames.Length)]
            : "Customer";

        bool isFilterMissing = UnityEngine.Random.value < noFilterChance;
        bool changeExhaust = UnityEngine.Random.value > 0.45f;
        int brokenWheelsCount = changeExhaust ? 1 : 2;

        int installedExhaust = UnityEngine.Random.Range(1, 3);
        int targetExhaust = changeExhaust
            ? GetDifferentType(installedExhaust, 1, 3)
            : installedExhaust;

        int installedFilter = UnityEngine.Random.Range(1, 3);
        int targetFilter = UnityEngine.Random.Range(1, 3);

        RepairJob newJob = new RepairJob
        {
            jobName = $"Order #{jobCounter} - {customer}",
            needsExhaustChange = changeExhaust,
            installedExhaustType = installedExhaust,
            exhaustType = targetExhaust,
            filterMissing = isFilterMissing,
            installedFilterType = installedFilter,
            filterType = targetFilter,
            cleanlinessNeeded = UnityEngine.Random.Range(80, 101),
            wheels = new WheelSpec[4]
        };

        List<int> wheelIndices = new List<int> { 0, 1, 2, 3 };
        HashSet<int> brokenWheelSet = new HashSet<int>();
        for (int b = 0; b < brokenWheelsCount; b++)
        {
            int pick = UnityEngine.Random.Range(0, wheelIndices.Count);
            brokenWheelSet.Add(wheelIndices[pick]);
            wheelIndices.RemoveAt(pick);
        }

        for (int i = 0; i < 4; i++)
        {
            int installedWheel = UnityEngine.Random.Range(1, 3);
            bool needsChange = brokenWheelSet.Contains(i);
            int targetWheel = needsChange
                ? GetDifferentType(installedWheel, 1, 3)
                : installedWheel;

            newJob.wheels[i] = new WheelSpec
            {
                wheelNumber = i + 1,
                needsChange = needsChange,
                installedWheelType = installedWheel,
                targetWheelType = targetWheel
            };
        }

        AddJobToUI(newJob);
        return newJob;
    }

    public void AddJobToUI(RepairJob job)
    {
        if (job == null || jobItemPrefab == null || jobListContainer == null) return;

        availableJobs.Add(job);

        JobUIItem itemUI = Instantiate(jobItemPrefab, jobListContainer);
        itemUI.Setup(job, OnJobAccepted);
    }

    private void OnJobAccepted(RepairJob job, JobUIItem itemUI)
    {
        activeJob = job;
        availableJobs.Remove(job);

        if (itemUI != null)
        {
            Destroy(itemUI.gameObject);
        }

        SpawnCar(job);
        RefreshJobStatus();
    }

    private GameObject GetRandomCarPrefab()
    {
        validCarPrefabsBuffer.Clear();

        if (carPrefabs != null)
        {
            for (int i = 0; i < carPrefabs.Length; i++)
            {
                if (carPrefabs[i] != null)
                {
                    validCarPrefabsBuffer.Add(carPrefabs[i]);
                }
            }
        }

        if (validCarPrefabsBuffer.Count > 0)
        {
            return validCarPrefabsBuffer[UnityEngine.Random.Range(0, validCarPrefabsBuffer.Count)];
        }

        return null;
    }

    private GameObject GetDefaultCarPrefab()
    {
        if (carPrefabs != null)
        {
            for (int i = 0; i < carPrefabs.Length; i++)
            {
                if (carPrefabs[i] != null)
                {
                    return carPrefabs[i];
                }
            }
        }

        return null;
    }

    private GameObject FindCarPrefabByName(string prefabName)
    {
        if (string.IsNullOrEmpty(prefabName) || carPrefabs == null) return null;

        string cleanTarget = prefabName.Replace("(Clone)", string.Empty).Trim();

        for (int i = 0; i < carPrefabs.Length; i++)
        {
            if (carPrefabs[i] != null &&
                string.Equals(carPrefabs[i].name, cleanTarget, StringComparison.OrdinalIgnoreCase))
            {
                return carPrefabs[i];
            }
        }

        return null;
    }

    private void SpawnCar(RepairJob job)
    {
        GameObject chosenCarPrefab = GetRandomCarPrefab();
        if (chosenCarPrefab == null) return;

        Vector3 spawnPos = carSpawnPoint != null ? carSpawnPoint.position : transform.position;
        Quaternion spawnRot = carSpawnPoint != null ? carSpawnPoint.rotation : transform.rotation;

        currentCar = Instantiate(chosenCarPrefab, spawnPos, spawnRot);
        SetupInitialCarParts(currentCar, job);
    }

    private void SetupInitialCarParts(GameObject car, RepairJob job)
    {
        if (car == null || job == null) return;

        GetCarSockets(car, out CarPartSocket exhaustSocket, tireSocketsBuffer);

        for (int i = 0; i < tireSocketsBuffer.Count && i < job.wheels.Length; i++)
        {
            ClearCarSocket(tireSocketsBuffer[i]);
            int spawnWheelLevel = Mathf.Clamp(job.wheels[i].installedWheelType, 1, 2);
            GameObject wheelPrefab = GetPrefabForType(wheelPrefabs, spawnWheelLevel);
            if (wheelPrefab != null)
            {
                GameObject wheelInstance = Instantiate(wheelPrefab);
                AssignPartLevel(wheelInstance, spawnWheelLevel);
                tireSocketsBuffer[i].InstallSpawnedPart(wheelInstance);
            }
        }

        if (exhaustSocket != null)
        {
            ClearCarSocket(exhaustSocket);
            int spawnExhaustLevel = Mathf.Clamp(job.installedExhaustType, 1, 2);
            GameObject exhaustPrefab = GetPrefabForType(exhaustPrefabs, spawnExhaustLevel);
            if (exhaustPrefab != null)
            {
                GameObject exhaustInstance = Instantiate(exhaustPrefab);
                AssignPartLevel(exhaustInstance, spawnExhaustLevel);
                ConfigureSpawnedExhaustFilter(exhaustInstance, job);
                exhaustSocket.InstallSpawnedPart(exhaustInstance);
            }
        }
    }

    private void ConfigureSpawnedExhaustFilter(GameObject exhaustObj, RepairJob job)
    {
        if (exhaustObj == null) return;

        if (job.filterMissing)
        {
            RemoveAllFiltersFromExhaust(exhaustObj);
            return;
        }

        int spawnFilterLevel = Mathf.Clamp(job.installedFilterType, 1, 2);
        ReplaceExhaustFilter(exhaustObj, spawnFilterLevel, UnityEngine.Random.Range(10f, 35f));
    }

    private GameObject ReplaceExhaustFilter(GameObject exhaustObj, int filterLevel, float condition)
    {
        if (exhaustObj == null) return null;

        Transform referenceTransform = FindPrimaryFilterTransform(exhaustObj);

        Transform parent = exhaustObj.transform;
        Vector3 localPos = new Vector3(-0.003f, 0.01f, -0.035f);
        Quaternion localRot = Quaternion.identity;

        if (referenceTransform != null)
        {
            parent = referenceTransform.parent;
            localPos = referenceTransform.localPosition;
            localRot = referenceTransform.localRotation;
        }

        RemoveAllFiltersFromExhaust(exhaustObj);

        int clampedLevel = Mathf.Clamp(filterLevel, 1, 3);
        GameObject filterPrefab = GetPrefabForType(filterPrefabs, clampedLevel);
        if (filterPrefab == null) return null;

        GameObject spawnedFilter = Instantiate(filterPrefab, parent);
        spawnedFilter.transform.localPosition = localPos;
        spawnedFilter.transform.localRotation = localRot;
        AssignPartLevel(spawnedFilter, clampedLevel);

        if (spawnedFilter.TryGetComponent(out FilterCondition newFilterCond))
        {
            newFilterCond.SetCondition(condition);
        }

        LockFilterInsideExhaust(spawnedFilter, exhaustObj);
        return spawnedFilter;
    }

    private Transform FindPrimaryFilterTransform(GameObject exhaustObj)
    {
        if (exhaustObj == null) return null;

        GameObject taggedFilter = FindChildByTag(exhaustObj.transform, filterTag);
        if (taggedFilter != null) return taggedFilter.transform;

        FilterCondition existingCond = exhaustObj.GetComponentInChildren<FilterCondition>(true);
        if (existingCond != null && existingCond.gameObject != exhaustObj) return existingCond.transform;

        Transform[] children = exhaustObj.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform t = children[i];
            if (t == null || t == exhaustObj.transform || IsHatchTransform(t)) continue;

            if (t.GetComponent<InstallablePart>() != null ||
                t.GetComponent<PartLevel>() != null ||
                t.GetComponent<Rigidbody>() != null ||
                t.name.IndexOf("filter", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return t;
            }
        }

        return null;
    }

    private bool IsHatchTransform(Transform t)
    {
        Transform current = t;
        while (current != null)
        {
            if (current.CompareTag("Hatch") || current.name.IndexOf("hatch", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            current = current.parent;
        }
        return false;
    }

    private void RemoveAllFiltersFromExhaust(GameObject exhaustObj)
    {
        if (exhaustObj == null) return;

        List<GameObject> candidates = new List<GameObject>();
        Transform[] children = exhaustObj.GetComponentsInChildren<Transform>(true);

        for (int i = 0; i < children.Length; i++)
        {
            Transform t = children[i];
            if (t == null || t == exhaustObj.transform || IsHatchTransform(t)) continue;

            bool isFilterObject =
                (!string.IsNullOrEmpty(filterTag) && t.CompareTag(filterTag)) ||
                t.GetComponent<FilterCondition>() != null ||
                t.GetComponent<InstallablePart>() != null ||
                t.GetComponent<PartLevel>() != null ||
                t.GetComponent<Rigidbody>() != null ||
                t.name.IndexOf("filter", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isFilterObject && !candidates.Contains(t.gameObject))
            {
                candidates.Add(t.gameObject);
            }
        }

        List<GameObject> rootsToRemove = new List<GameObject>();
        for (int i = 0; i < candidates.Count; i++)
        {
            GameObject candidate = candidates[i];
            bool hasAncestorInCandidates = false;

            for (int j = 0; j < candidates.Count; j++)
            {
                if (i == j) continue;
                if (candidate.transform.IsChildOf(candidates[j].transform))
                {
                    hasAncestorInCandidates = true;
                    break;
                }
            }

            if (!hasAncestorInCandidates)
            {
                rootsToRemove.Add(candidate);
            }
        }

        for (int i = 0; i < rootsToRemove.Count; i++)
        {
            GameObject oldFilter = rootsToRemove[i];
            if (oldFilter == null) continue;
            oldFilter.SetActive(false);
            oldFilter.transform.SetParent(null);
            Destroy(oldFilter);
        }
    }

    private void LockFilterInsideExhaust(GameObject filterObj, GameObject exhaustObj)
    {
        if (filterObj == null) return;

        Rigidbody[] rbs = filterObj.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rbs.Length; i++)
        {
            if (rbs[i] != null)
            {
                rbs[i].linearVelocity = Vector3.zero;
                rbs[i].angularVelocity = Vector3.zero;
                rbs[i].useGravity = false;
                rbs[i].isKinematic = true;
            }
        }

        Collider[] filterCols = filterObj.GetComponentsInChildren<Collider>(true);
        Collider[] exhaustCols = exhaustObj != null ? exhaustObj.GetComponentsInChildren<Collider>(true) : null;

        for (int i = 0; i < filterCols.Length; i++)
        {
            if (filterCols[i] == null) continue;
            filterCols[i].enabled = false;

            if (exhaustCols != null)
            {
                for (int j = 0; j < exhaustCols.Length; j++)
                {
                    if (exhaustCols[j] != null && exhaustCols[j] != filterCols[i])
                    {
                        Physics.IgnoreCollision(filterCols[i], exhaustCols[j], true);
                    }
                }
            }
        }
    }

    public bool IsCarRepaired()
    {
        if (activeJob == null || currentCar == null) return false;

        RefreshJobStatus();
        return isCarRepaired;
    }

    public void RefreshJobStatus()
    {
        if (activeJob == null || currentCar == null) return;

        GetCarSockets(currentCar, out CarPartSocket exhaustSocket, tireSocketsBuffer);

        GameObject installedExhaust = exhaustSocket != null ? exhaustSocket.currentInstalledPart : null;
        bool hasExhaust = installedExhaust != null;
        int currentExhaustType = hasExhaust ? GetPartLevel(installedExhaust, 1) : 0;
        bool exhaustDone = hasExhaust && currentExhaustType == activeJob.exhaustType;

        bool hasFilter = false;
        int currentFilterType = 0;
        float currentCleanliness = 0f;
        bool filterDone = false;

        if (hasExhaust)
        {
            FilterCondition filterCond = installedExhaust.GetComponentInChildren<FilterCondition>(true);
            GameObject filterObj = filterCond != null
                ? filterCond.gameObject
                : FindChildByTag(installedExhaust.transform, filterTag);

            if (filterObj != null)
            {
                hasFilter = true;
                currentFilterType = GetPartLevel(filterObj, 1);
                currentCleanliness = filterCond != null ? filterCond.condition : 100f;
                filterDone = currentFilterType == activeJob.filterType && currentCleanliness >= activeJob.cleanlinessNeeded;
            }
        }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<b>{activeJob.jobName}</b><br><size=15px>");

        string exhaustLine = hasExhaust
            ? $"Exhaust: Type {activeJob.exhaustType} (Current: Type {currentExhaustType})"
            : $"Exhaust: Type {activeJob.exhaustType} (Missing)";
        sb.AppendLine(FormatChecklistLine(exhaustLine, exhaustDone));

        string filterLine = hasFilter
            ? $"Filter: Type {activeJob.filterType} | Min {Mathf.RoundToInt(activeJob.cleanlinessNeeded)}% (Current: Type {currentFilterType}, {Mathf.RoundToInt(currentCleanliness)}%)"
            : $"Filter: Type {activeJob.filterType} | Min {Mathf.RoundToInt(activeJob.cleanlinessNeeded)}% (Missing)";
        sb.AppendLine(FormatChecklistLine(filterLine, filterDone));

        bool allWheelsDone = true;

        for (int i = 0; i < activeJob.wheels.Length; i++)
        {
            CarPartSocket tireSocket = i < tireSocketsBuffer.Count ? tireSocketsBuffer[i] : null;
            GameObject installedWheel = tireSocket != null ? tireSocket.currentInstalledPart : null;

            bool hasWheel = installedWheel != null;
            int currentWheelType = hasWheel ? GetPartLevel(installedWheel, 1) : 0;
            int targetWheelType = activeJob.wheels[i].targetWheelType;
            bool wheelDone = hasWheel && currentWheelType == targetWheelType;

            if (!wheelDone)
            {
                allWheelsDone = false;
            }

            int wheelNum = activeJob.wheels[i].wheelNumber;
            string wheelLine = hasWheel
                ? $"Wheel {wheelNum}: Type {targetWheelType} (Current: Type {currentWheelType})"
                : $"Wheel {wheelNum}: Type {targetWheelType} (Missing)";

            sb.AppendLine(FormatChecklistLine(wheelLine, wheelDone));
        }

        isCarRepaired = exhaustDone && filterDone && allWheelsDone;

        if (finishJobButton != null)
        {
            finishJobButton.interactable = isCarRepaired;
        }

        if (textList != null)
        {
            textList.richText = true;
            textList.text = sb.ToString();
            textList.ForceMeshUpdate();
        }
    }

    public int howMuchMoneyUGet()
    {
        if (activeJob == null) return 0;

        int totalMoney = UnityEngine.Random.Range(50, 150);

        if (activeJob.needsExhaustChange)
        {
            if(activeJob.filterType == 1 || activeJob.filterType == 2)
            {
                totalMoney += activeJob.filterType * 300;
            }
            else
            {
                totalMoney += 1200;
            }
        }

        if (activeJob.filterMissing)
        {
            totalMoney += 60;
        }
        else if (activeJob.installedFilterType != activeJob.filterType)
        {
            totalMoney += 50 + (activeJob.filterType * 125);
        }
        else
        {
            totalMoney += 35 + (activeJob.filterType * 100);
        }

        if (activeJob.cleanlinessNeeded >= 95)
        {
            totalMoney += 50;
        }

        if (activeJob.wheels != null)
        {
            for (int i = 0; i < activeJob.wheels.Length; i++)
            {
                if (activeJob.wheels[i].needsChange)
                {
                    if(activeJob.wheels[i].targetWheelType == 2 || activeJob.wheels[i].targetWheelType == 1)
                    {
                        totalMoney += 45 + (activeJob.wheels[i].targetWheelType * 175);
                    }
                    else
                    {
                        totalMoney += 850;
                    }
                }
            }
        }

        return totalMoney;
    }

    public void FinishJob()
    {
        if (activeJob == null || currentCar == null) return;

        RefreshJobStatus();
        if (!isCarRepaired) return;

        if (currentCar.TryGetComponent(out WaypointCar waypointCar))
        {
            waypointCar.StartDriving();
        }

        if (textList != null)
        {
            textList.text = $"<color={completedHexColor}><s>{activeJob.jobName} - COMPLETED</s></color>";
        }

        if (finishJobButton != null)
        {
            finishJobButton.interactable = false;
        }

        InteractText interactText = FindAnyObjectByType<InteractText>(FindObjectsInactive.Include);
        int money = howMuchMoneyUGet();

        if (interactText != null)
        {
            interactText.PopUpText("Gained " + money + " $", 2f);
        }

        ShopManager shopManager = FindAnyObjectByType<ShopManager>(FindObjectsInactive.Include);

        if(shopManager != null)
        {
            shopManager.playerMoney += money;
            shopManager.UpdateMoneyUI();
        }

        completedOrdersCount++;
        activeJob = null;
        isCarRepaired = false;

        SaveSystem.SaveGame(SaveSystem.CurrentSlot);

        GameObject runnerObj = new GameObject("JobTimerRunner");
        JobTimerRunner runner = runnerObj.AddComponent<JobTimerRunner>();
        runner.StartCoroutine(WaitForAnotherCar(runnerObj));
    }

    private IEnumerator WaitForAnotherCar(GameObject runnerObj)
    {
        yield return new WaitForSeconds(5f);
        CreateAJob();
        if (runnerObj != null)
        {
            Destroy(runnerObj);
        }
    }

    public int GetCompletedOrdersCount()
    {
        return completedOrdersCount;
    }

    public int GetJobCounter()
    {
        return jobCounter;
    }

    public List<RepairJob> GetAvailableJobsSnapshot()
    {
        return new List<RepairJob>(availableJobs);
    }

    public void ClearJobListUI()
    {
        availableJobs.Clear();

        if (jobListContainer != null)
        {
            for (int i = jobListContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(jobListContainer.GetChild(i).gameObject);
            }
        }
    }

    public void ResetForNewGame()
    {
        completedOrdersCount = 0;
        jobCounter = 0;
        activeJob = null;
        isCarRepaired = false;

        if (currentCar != null)
        {
            currentCar.transform.SetParent(null);
            Destroy(currentCar);
            currentCar = null;
        }

        ClearJobListUI();

        if (textList != null)
        {
            textList.text = string.Empty;
        }

        if (finishJobButton != null)
        {
            finishJobButton.interactable = false;
        }

        CreateAJob();
    }

    public void LoadFromSaveData(SaveData data)
    {
        if (data == null) return;

        completedOrdersCount = data.completedOrders;
        jobCounter = Mathf.Max(data.jobCounter, data.completedOrders);
        activeJob = data.hasActiveJob ? data.activeJob : null;
        currentCar = null;

        ClearJobListUI();

        if (data.availableJobs != null)
        {
            for (int i = 0; i < data.availableJobs.Count; i++)
            {
                AddJobToUI(data.availableJobs[i]);
            }
        }

        if (data.cars != null)
        {
            for (int i = 0; i < data.cars.Count; i++)
            {
                SavedCarData carData = data.cars[i];
                GameObject prefabToSpawn = FindCarPrefabByName(carData.carPrefabName);
                if (prefabToSpawn == null)
                {
                    prefabToSpawn = GetDefaultCarPrefab();
                }

                if (prefabToSpawn == null) continue;

                GameObject spawnedCar = Instantiate(prefabToSpawn, carData.carPosition, carData.carRotation);

                if (spawnedCar.TryGetComponent(out WaypointCar wpCar))
                {
                    wpCar.autoFindWaypoints = false;
                    wpCar.FindWaypoints();
                    wpCar.currentPoint = carData.carWaypointIndex;
                    wpCar.isMoving = carData.carIsMoving;
                }

                RestoreSavedCarParts(spawnedCar, carData);

                if (carData.isCurrentJobCar || currentCar == null)
                {
                    currentCar = spawnedCar;
                }
            }
        }

        if (activeJob != null && currentCar != null)
        {
            RefreshJobStatus();
        }
        else
        {
            if (textList != null) textList.text = string.Empty;
            if (availableJobs.Count == 0)
            {
                CreateAJob();
            }
        }
    }

    private void RestoreSavedCarParts(GameObject car, SavedCarData data)
    {
        GetCarSockets(car, out CarPartSocket exhaustSocket, tireSocketsBuffer);

        for (int i = 0; i < tireSocketsBuffer.Count && i < data.installedWheelTypes.Length; i++)
        {
            int wheelType = data.installedWheelTypes[i];
            if (wheelType <= 0)
            {
                ClearCarSocket(tireSocketsBuffer[i]);
                StartCoroutine(EnforceEmptySocketNextFrame(tireSocketsBuffer[i]));
                continue;
            }

            ClearCarSocket(tireSocketsBuffer[i]);
            GameObject wheelPrefab = GetPrefabForType(wheelPrefabs, wheelType);
            if (wheelPrefab != null)
            {
                GameObject wheelInstance = Instantiate(wheelPrefab);
                AssignPartLevel(wheelInstance, wheelType);
                tireSocketsBuffer[i].InstallSpawnedPart(wheelInstance);
            }
        }

        if (exhaustSocket != null)
        {
            if (data.installedExhaustType <= 0)
            {
                ClearCarSocket(exhaustSocket);
                StartCoroutine(EnforceEmptySocketNextFrame(exhaustSocket));
            }
            else
            {
                ClearCarSocket(exhaustSocket);
                GameObject exhaustPrefab = GetPrefabForType(exhaustPrefabs, data.installedExhaustType);
                if (exhaustPrefab != null)
                {
                    GameObject exhaustInstance = Instantiate(exhaustPrefab);
                    AssignPartLevel(exhaustInstance, data.installedExhaustType);

                    if (!data.hasFilter)
                    {
                        RemoveAllFiltersFromExhaust(exhaustInstance);
                    }
                    else
                    {
                        ReplaceExhaustFilter(exhaustInstance, data.installedFilterType, data.filterCondition);
                    }

                    exhaustSocket.InstallSpawnedPart(exhaustInstance);
                }
            }
        }
    }

    private void ClearCarSocket(CarPartSocket socket)
    {
        if (socket == null) return;
        if (socket.currentInstalledPart != null)
        {
            GameObject oldPart = socket.currentInstalledPart;
            oldPart.SetActive(false);
            oldPart.transform.SetParent(null);
            Destroy(oldPart);
            socket.currentInstalledPart = null;
        }
    }

    private IEnumerator EnforceEmptySocketNextFrame(CarPartSocket socket)
    {
        yield return null;
        ClearCarSocket(socket);
        if (activeJob != null && currentCar != null)
        {
            RefreshJobStatus();
        }
    }

    public GameObject SpawnPartByLevel(bool isExhaust, bool isFilter, bool isWheel, int level, Vector3 pos, Quaternion rot)
    {
        GameObject[] pool = isExhaust ? exhaustPrefabs : (isFilter ? filterPrefabs : (isWheel ? wheelPrefabs : null));
        GameObject prefab = GetPrefabForType(pool, level);
        if (prefab == null) return null;

        GameObject instance = Instantiate(prefab, pos, rot);
        AssignPartLevel(instance, level);
        return instance;
    }

    public GameObject FindPrefabByName(string prefabName)
    {
        GameObject carMatch = FindCarPrefabByName(prefabName);
        if (carMatch != null) return carMatch;

        GameObject[][] groups = { exhaustPrefabs, filterPrefabs, wheelPrefabs };
        for (int g = 0; g < groups.Length; g++)
        {
            if (groups[g] == null) continue;
            for (int i = 0; i < groups[g].Length; i++)
            {
                if (groups[g][i] != null &&
                    string.Equals(groups[g][i].name, prefabName, StringComparison.OrdinalIgnoreCase))
                {
                    return groups[g][i];
                }
            }
        }
        return null;
    }

    private void GetCarSockets(GameObject car, out CarPartSocket exhaustSocket, List<CarPartSocket> tireSockets)
    {
        exhaustSocket = null;
        tireSockets.Clear();

        if (car == null) return;

        CarPartSocket[] allSockets = car.GetComponentsInChildren<CarPartSocket>(true);
        for (int i = 0; i < allSockets.Length; i++)
        {
            if (allSockets[i] == null) continue;

            if (allSockets[i].socketType == PartType.Exhaust && exhaustSocket == null)
            {
                exhaustSocket = allSockets[i];
            }
            else if (allSockets[i].socketType == PartType.Tire)
            {
                tireSockets.Add(allSockets[i]);
            }
        }

        tireSockets.Sort((a, b) => CompareNatural(a.name, b.name));
    }

    private string FormatChecklistLine(string text, bool isGood)
    {
        if (isGood)
        {
            return $"<color={completedHexColor}><s>- {text}</s></color>";
        }

        return $"<color={pendingHexColor}>- {text}</color>";
    }

    private void AssignPartLevel(GameObject obj, int level)
    {
        if (obj == null) return;

        int pickupLayer = SaveSystem.GetPickUpLayer();
        if (pickupLayer > 0 && (obj.layer == 0 || obj.layer == 2))
        {
            SaveSystem.SetLayerRecursive(obj, pickupLayer);
        }

        if (!obj.TryGetComponent(out PartLevel partLevel))
        {
            partLevel = obj.AddComponent<PartLevel>();
        }
        partLevel.level = level;

        if (!obj.TryGetComponent(out SaveableEntity entity))
        {
            entity = obj.AddComponent<SaveableEntity>();
            entity.isSceneObject = false;
            entity.prefabName = obj.name.Replace("(Clone)", string.Empty).Trim();
        }
    }

    private int GetPartLevel(GameObject obj, int fallback)
    {
        if (obj == null) return fallback;

        PartLevel partLevel = obj.GetComponentInParent<PartLevel>();
        if (partLevel == null)
        {
            partLevel = obj.GetComponentInChildren<PartLevel>(true);
        }
        if (partLevel != null)
        {
            return partLevel.level;
        }

        InstallablePart installable = obj.GetComponentInParent<InstallablePart>();
        if (installable == null)
        {
            installable = obj.GetComponentInChildren<InstallablePart>(true);
        }
        if (installable != null)
        {
            int reflectedLevel = ReadLevelFromInstallablePart(installable);
            if (reflectedLevel >= 1 && reflectedLevel <= 3)
            {
                return reflectedLevel;
            }
        }

        string cleanName = obj.name.Replace("(Clone)", string.Empty).Trim();
        MatchCollection matches = Regex.Matches(cleanName, "[1-3]");
        if (matches.Count > 0 && int.TryParse(matches[matches.Count - 1].Value, out int parsedLevel))
        {
            return parsedLevel;
        }

        return fallback;
    }

    private int ReadLevelFromInstallablePart(InstallablePart installable)
    {
        Type type = installable.GetType();
        string[] candidateNames = { "level", "partLevel", "tier", "typeIndex", "wheelType", "exhaustType", "filterType" };
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase;

        for (int i = 0; i < candidateNames.Length; i++)
        {
            FieldInfo field = type.GetField(candidateNames[i], flags);
            if (field != null && field.FieldType == typeof(int))
            {
                return (int)field.GetValue(installable);
            }

            PropertyInfo prop = type.GetProperty(candidateNames[i], flags);
            if (prop != null && prop.PropertyType == typeof(int) && prop.CanRead)
            {
                return (int)prop.GetValue(installable);
            }
        }

        return 0;
    }

    private GameObject GetPrefabForType(GameObject[] prefabs, int typeIndex1Based)
    {
        if (prefabs == null || prefabs.Length == 0) return null;
        int idx = Mathf.Clamp(typeIndex1Based - 1, 0, prefabs.Length - 1);
        return prefabs[idx];
    }

    private int GetDifferentType(int excludedType, int minInclusive, int maxInclusive)
    {
        if (maxInclusive <= minInclusive) return minInclusive;

        int chosen = excludedType;
        int safety = 0;
        while (chosen == excludedType && safety < 20)
        {
            chosen = UnityEngine.Random.Range(minInclusive, maxInclusive + 1);
            safety++;
        }
        return chosen;
    }

    private GameObject FindChildByTag(Transform parent, string tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;

        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child != parent && child.CompareTag(tag))
            {
                return child.gameObject;
            }
        }
        return null;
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
            {
                return numA.CompareTo(numB);
            }

            return string.Compare(partsA[i], partsB[i], StringComparison.OrdinalIgnoreCase);
        }

        return partsA.Length.CompareTo(partsB.Length);
    }
}