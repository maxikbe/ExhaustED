using UnityEngine;

public enum PartType
{
    Exhaust,
    Tire
}

public class InstallablePart : MonoBehaviour
{
    public PartType partType = PartType.Exhaust;
    public string partName = "New Exhaust";
}