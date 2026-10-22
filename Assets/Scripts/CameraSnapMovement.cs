using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class CameraSnapMovement : MonoBehaviour
{
    [Header("Current Node")]
    public CameraNode currentNode;

    [Header("Transition Settings")]
    public float transitionDuration = 0.8f;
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
    private Coroutine moveCoroutine;

    private void OnEnable()
    {
        if (MovementUI != null) MovementUI.SetActive(true);
        UpdateUIText();
    }

    private void OnDisable()
    {
        if (MovementUI != null) MovementUI.SetActive(false);
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        isMoving = false;
    }

    private void Start()
    {
        FindUITexts();

        if (currentNode != null)
        {
            transform.position = currentNode.transform.position;
            transform.rotation = currentNode.transform.rotation;
            UpdateUIText();
        }
    }

    private void FindUITexts()
    {
        if (MovementUI != null)
        {
            if (leftText == null)
            {
                Transform leftObj = MovementUI.transform.Find("LeftText");
                if (leftObj != null) leftText = leftObj.GetComponent<TextMeshProUGUI>();
            }

            if (rightText == null)
            {
                Transform rightObj = MovementUI.transform.Find("RightText");
                if (rightObj != null) rightText = rightObj.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    private void Update()
    {
        UpdateUIText();

        if (isLocked || isMoving || currentNode == null || Keyboard.current == null) return;

        if (Keyboard.current[leftKey].wasPressedThisFrame && currentNode.leftNode != null)
        {
            SnapToNode(currentNode.leftNode);
        }
        else if (Keyboard.current[rightKey].wasPressedThisFrame && currentNode.rightNode != null)
        {
            SnapToNode(currentNode.rightNode);
        }
    }

    public void SnapToNode(CameraNode targetNode, bool instant = false)
    {
        if (targetNode == null) return;

        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        if (instant)
        {
            transform.position = targetNode.transform.position;
            transform.rotation = targetNode.transform.rotation;
            currentNode = targetNode;
            isMoving = false;
            UpdateUIText();
        }
        else
        {
            moveCoroutine = StartCoroutine(MoveToNodeRoutine(targetNode));
        }
    }

    private IEnumerator MoveToNodeRoutine(CameraNode targetNode)
    {
        isMoving = true;
        currentNode = targetNode;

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

        isMoving = false;
        moveCoroutine = null;
        UpdateUIText();
    }

    public void UpdateUIText()
    {
        FindUITexts();

        if (leftText != null)
        {
            leftText.text = (currentNode != null && currentNode.leftNode != null && !isLocked && !isMoving) ? "<-- " + leftKey : "";
        }

        if (rightText != null)
        {
            rightText.text = (currentNode != null && currentNode.rightNode != null && !isLocked && !isMoving) ? rightKey + " -->" : "";
        }
    }
}