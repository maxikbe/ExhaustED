using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class CameraSnapMovement : MonoBehaviour
{
    [Header("Starting Position")]
    public CameraNode currentNode;

    [Header("Transition Settings")]
    public float transitionDuration = 1.0f;
    public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Movement UI Panel")]
    public GameObject MovementUI;

    [Header("Keyboard Settings")]
    public Key leftKey = Key.A;
    public Key rightKey = Key.D;

    [HideInInspector]
    public bool isLocked = false;

    private TextMeshProUGUI leftText;
    private TextMeshProUGUI rightText;
    private bool isMoving = false;

    private void Start()
    {
        if (MovementUI != null)
        {
            Transform leftObj = MovementUI.transform.Find("LeftText");
            if (leftObj != null) leftText = leftObj.GetComponent<TextMeshProUGUI>();

            Transform rightObj = MovementUI.transform.Find("RightText");
            if (rightObj != null) rightText = rightObj.GetComponent<TextMeshProUGUI>();
        }

        if (currentNode != null)
        {
            transform.position = currentNode.transform.position;
            transform.rotation = currentNode.transform.rotation;
            UpdateUIText();
        }
    }

    private void Update()
    {
        UpdateUIText();
        if (isLocked || isMoving || currentNode == null || Keyboard.current == null) return;

        if (Keyboard.current[leftKey].wasPressedThisFrame && currentNode.leftNode != null)
        {
            StartCoroutine(MoveToNode(currentNode.leftNode));
        }
        else if (Keyboard.current[rightKey].wasPressedThisFrame && currentNode.rightNode != null)
        {
            StartCoroutine(MoveToNode(currentNode.rightNode));
        }
    }

    private IEnumerator MoveToNode(CameraNode targetNode)
    {
        isMoving = true;

        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        Vector3 targetPos = targetNode.transform.position;
        Quaternion targetRot = targetNode.transform.rotation;

        float elapsedTime = 0f;

        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = transitionCurve.Evaluate(elapsedTime / transitionDuration);

            transform.position = Vector3.Lerp(startPos, targetPos, t);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t);

            yield return null;
        }

        transform.position = targetPos;
        transform.rotation = targetRot;

        currentNode = targetNode;
        isMoving = false;

        UpdateUIText();
    }

    private void UpdateUIText()
    {
        if (leftText != null)
        {
            leftText.text = (currentNode.leftNode != null && !isLocked && !isMoving) ? "<-- " + leftKey : "";
        }

        if (rightText != null)
        {
            rightText.text = (currentNode.rightNode != null && !isLocked && !isMoving) ? rightKey + " -->" : "";
        }
    }
}