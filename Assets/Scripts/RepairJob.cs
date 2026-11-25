using System;
using UnityEngine;

[Serializable]
public struct WheelSpec
{
    public int wheelNumber;
    public bool needsChange;
    [Range(1, 2)]
    public int installedWheelType;
    [Range(1, 3)]
    public int targetWheelType;
}

[Serializable]
public class RepairJob
{
    public string jobName;

    public bool needsExhaustChange;
    [Range(1, 2)]
    public int installedExhaustType;
    [Range(1, 3)]
    public int exhaustType;

    public bool filterMissing;
    [Range(1, 2)]
    public int installedFilterType;
    [Range(1, 3)]
    public int filterType;
    [Range(0f, 100f)]
    public float cleanlinessNeeded;

    public WheelSpec[] wheels = new WheelSpec[4];
}