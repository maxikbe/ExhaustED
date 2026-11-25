using System;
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
    [SerializeField] private GameObject carPrefab;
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
    private int jobCounter = 0;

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

        if (createOneJobOnStart)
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

    private void SpawnCar(RepairJob job)
    {
        if (carPrefab == null) return;

        Vector3 spawnPos = carSpawnPoint != null ? carSpawnPoint.position : transform.position;
        Quaternion spawnRot = carSpawnPoint != null ? carSpawnPoint.rotation : transform.rotation;

        currentCar = Instantiate(carPrefab, spawnPos, spawnRot);
        SetupInitialCarParts(currentCar, job);
    }

    private void SetupInitialCarParts(GameObject car, RepairJob job)
    {
        if (car == null || job == null) return;

        GetCarSockets(car, out CarPartSocket exhaustSocket, tireSocketsBuffer);

        for (int i = 0; i < tireSocketsBuffer.Count && i < job.wheels.Length; i++)
        {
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
            int spawnExhaustLevel = Mathf.Clamp(job.installedExhaustType, 1, 2);
            GameObject exhaustPrefab = GetPrefabForType(exhaustPrefabs, spawnExhaustLevel);
            if (exhaustPrefab != null)
            {
                GameObject exhaustInstance = Instantiate(exhaustPrefab);
                AssignPartLevel(exhaustInstance, spawnExhaustLevel);
                exhaustSocket.InstallSpawnedPart(exhaustInstance);

                ConfigureSpawnedExhaustFilter(exhaustInstance, job);
            }
        }
    }

    private void ConfigureSpawnedExhaustFilter(GameObject exhaustObj, RepairJob job)
    {
        if (exhaustObj == null) return;

        FilterCondition existingFilterCond = exhaustObj.GetComponentInChildren<FilterCondition>(true);
        GameObject existingFilterObj = existingFilterCond != null
            ? existingFilterCond.gameObject
            : FindChildByTag(exhaustObj.transform, filterTag);

        if (job.filterMissing)
        {
            if (existingFilterObj != null)
            {
                Destroy(existingFilterObj);
            }
            return;
        }

        int spawnFilterLevel = Mathf.Clamp(job.installedFilterType, 1, 2);
        GameObject filterPrefab = GetPrefabForType(filterPrefabs, spawnFilterLevel);

        if (filterPrefab != null)
        {
            Transform parent = exhaustObj.transform;
            Vector3 localPos = new Vector3(0f, 0.1f, -0.035f);
            Quaternion localRot = Quaternion.identity;

            if (existingFilterObj != null)
            {
                parent = existingFilterObj.transform.parent;
                localPos = existingFilterObj.transform.localPosition;
                localRot = existingFilterObj.transform.localRotation;
                Destroy(existingFilterObj);
            }

            GameObject spawnedFilter = Instantiate(filterPrefab, parent);
            spawnedFilter.transform.localPosition = localPos;
            spawnedFilter.transform.localRotation = localRot;
            AssignPartLevel(spawnedFilter, spawnFilterLevel);

            if (spawnedFilter.TryGetComponent(out FilterCondition newFilterCond))
            {
                newFilterCond.SetCondition(UnityEngine.Random.Range(10f, 35f));
            }
        }
        else if (existingFilterObj != null)
        {
            AssignPartLevel(existingFilterObj, spawnFilterLevel);
            if (existingFilterCond != null)
            {
                existingFilterCond.SetCondition(UnityEngine.Random.Range(10f, 35f));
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
        StringBuilder wheelDebugBuilder = new StringBuilder();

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

            wheelDebugBuilder.Append($"W{wheelNum}:{(hasWheel ? $"T{currentWheelType}" : "None")} ");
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

        activeJob = null;
        isCarRepaired = false;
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
        if (!obj.TryGetComponent(out PartLevel partLevel))
        {
            partLevel = obj.AddComponent<PartLevel>();
        }
        partLevel.level = level;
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