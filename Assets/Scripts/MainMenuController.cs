using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Building POV Camera")]
    [SerializeField] private Transform menuCameraPoint;
    [SerializeField] private bool subtleCameraSway = true;
    [SerializeField] private float swayAngle = 1.5f;
    [SerializeField] private float swaySpeed = 0.4f;
    [SerializeField] private float transitionDuration = 1.2f;

    [Header("Main Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject mainButtonsPanel;
    [SerializeField] private GameObject saveSlotsPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject gameplayHUD;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button savesButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button savesBackButton;
    [SerializeField] private Button settingsBackButton;

    [Header("3 Save Slots")]
    [SerializeField] private SaveSlotUI[] saveSlots = new SaveSlotUI[3];

    [Header("In-Game Pause / Save Menu")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button saveGameButton;
    [SerializeField] private TextMeshProUGUI saveGameButtonText;
    [SerializeField] private Button pauseSettingsButton;
    [SerializeField] private Button returnToMenuButton;

    [Header("Player References")]
    [SerializeField] private GameObject player;
    [SerializeField] private PlayerMovement playerMovementScript;
    [SerializeField] private SmoothCameraLook smoothCameraLook;

    private Camera mainCam;
    private Transform originalCamParent;
    private Vector3 originalCamLocalPos;
    private Quaternion originalCamLocalRot;

    private Vector3 initialPlayerPos;
    private Quaternion initialPlayerRot;
    private bool hasCapturedInitialPlayerPose;

    private bool isInMenu = true;
    private bool isTransitioning = false;
    private bool isPaused = false;
    private bool settingsOpenedFromPause = false;

    private void OnEnable()
    {
        SaveSlotUI.OnAnySlotSelected += HandleSlotSelected;
        SaveSlotUI.OnAnySlotDeleted += HandleSlotDeleted;
    }

    private void OnDisable()
    {
        SaveSlotUI.OnAnySlotSelected -= HandleSlotSelected;
        SaveSlotUI.OnAnySlotDeleted -= HandleSlotDeleted;
    }

    private void Start()
    {
        mainCam = Camera.main;
        EnsureIndependentPanels();
        ResolvePlayerReferences();
        SaveSystem.CaptureInitialSceneSnapshot();

        if (player != null && !hasCapturedInitialPlayerPose)
        {
            initialPlayerPos = player.transform.position;
            initialPlayerRot = player.transform.rotation;
            hasCapturedInitialPlayerPose = true;
        }

        if (saveGameButton != null && saveGameButtonText == null)
        {
            saveGameButtonText = saveGameButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        WireButtons();
        InitializeSaveSlots();
        EnterMenuPOV();
    }

    private void EnsureIndependentPanels()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null && mainMenuPanel != null)
        {
            rootCanvas = mainMenuPanel.GetComponentInParent<Canvas>();
        }

        if (rootCanvas == null) return;

        if (settingsPanel != null && mainMenuPanel != null && settingsPanel.transform.IsChildOf(mainMenuPanel.transform))
        {
            settingsPanel.transform.SetParent(rootCanvas.transform, false);
        }

        if (pauseMenuPanel != null && mainMenuPanel != null && pauseMenuPanel.transform.IsChildOf(mainMenuPanel.transform))
        {
            pauseMenuPanel.transform.SetParent(rootCanvas.transform, false);
        }
    }

    private void ResolvePlayerReferences()
    {
        if (player == null)
        {
            try
            {
                player = GameObject.FindGameObjectWithTag("Player");
            }
            catch (UnityException) { }
        }

        if (playerMovementScript == null)
        {
            playerMovementScript = player != null
                ? player.GetComponentInChildren<PlayerMovement>(true)
                : FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);

            if (player == null && playerMovementScript != null)
            {
                player = playerMovementScript.gameObject;
            }
        }

        if (smoothCameraLook == null)
        {
            if (mainCam != null) smoothCameraLook = mainCam.GetComponentInParent<SmoothCameraLook>();
            if (smoothCameraLook == null && player != null) smoothCameraLook = player.GetComponentInChildren<SmoothCameraLook>(true);
            if (smoothCameraLook == null) smoothCameraLook = FindFirstObjectByType<SmoothCameraLook>(FindObjectsInactive.Include);
        }
    }

    private void WireButtons()
    {
        BindButton(playButton, PlayDefaultOrContinue);
        BindButton(newGameButton, StartNewGame);
        BindButton(savesButton, OpenSavesPanel);
        BindButton(settingsButton, OpenSettingsFromMainMenu);
        BindButton(quitButton, QuitGame);
        BindButton(savesBackButton, BackToMainButtons);
        BindButton(settingsBackButton, CloseSettingsPanel);

        BindButton(resumeButton, ResumeGame);
        BindButton(saveGameButton, SaveCurrentSlot);
        BindButton(pauseSettingsButton, OpenSettingsFromPause);
        BindButton(returnToMenuButton, ReturnToMainMenu);
    }

    private void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveListener(action);
        btn.onClick.AddListener(action);
    }

    private void InitializeSaveSlots()
    {
        bool needsAutoFind = saveSlots == null || saveSlots.Length == 0;
        if (!needsAutoFind)
        {
            bool anyValid = false;
            for (int i = 0; i < saveSlots.Length; i++)
            {
                if (saveSlots[i] != null)
                {
                    anyValid = true;
                    break;
                }
            }
            needsAutoFind = !anyValid;
        }

        if (needsAutoFind)
        {
            saveSlots = saveSlotsPanel != null
                ? saveSlotsPanel.GetComponentsInChildren<SaveSlotUI>(true)
                : FindObjectsByType<SaveSlotUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            System.Array.Sort(saveSlots, (a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        }

        for (int i = 0; i < saveSlots.Length; i++)
        {
            if (saveSlots[i] == null) continue;
            saveSlots[i].slotIndex = i + 1;
            saveSlots[i].Initialize(HandleSlotSelected, HandleSlotDeleted);
        }
    }

    private void RefreshAllSaveSlots()
    {
        InitializeSaveSlots();
        if (saveSlots == null) return;

        for (int i = 0; i < saveSlots.Length; i++)
        {
            if (saveSlots[i] != null)
            {
                saveSlots[i].Refresh();
            }
        }
    }

    public void EnterMenuPOV()
    {
        isInMenu = true;
        isTransitioning = false;
        isPaused = false;
        Time.timeScale = 1f;

        if (mainCam != null)
        {
            if (originalCamParent == null && mainCam.transform.parent != null)
            {
                originalCamParent = mainCam.transform.parent;
                originalCamLocalPos = mainCam.transform.localPosition;
                originalCamLocalRot = mainCam.transform.localRotation;
            }

            if (menuCameraPoint != null)
            {
                mainCam.transform.SetParent(null);
                mainCam.transform.position = menuCameraPoint.position;
                mainCam.transform.rotation = menuCameraPoint.rotation;
            }
        }

        if (playerMovementScript != null) playerMovementScript.enabled = false;
        if (smoothCameraLook != null)
        {
            smoothCameraLook.isCameraLocked = true;
            smoothCameraLook.enabled = false;
        }

        if (player != null && player.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
        if (saveSlotsPanel != null) saveSlotsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (gameplayHUD != null) gameplayHUD.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (isInMenu || isPaused)
        {
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        if (isInMenu)
        {
            if (isTransitioning || mainCam == null || menuCameraPoint == null) return;

            mainCam.transform.position = menuCameraPoint.position;

            if (subtleCameraSway)
            {
                float yawOffset = Mathf.Sin(Time.time * swaySpeed) * swayAngle;
                float pitchOffset = Mathf.Cos(Time.time * swaySpeed * 0.7f) * (swayAngle * 0.4f);
                mainCam.transform.rotation = menuCameraPoint.rotation * Quaternion.Euler(pitchOffset, yawOffset, 0f);
            }
            else
            {
                mainCam.transform.rotation = menuCameraPoint.rotation;
            }
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[Key.Escape].wasPressedThisFrame)
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                CloseSettingsPanel();
            }
            else if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PlayDefaultOrContinue()
    {
        int recentSlot = SaveSystem.GetMostRecentSlot();
        if (recentSlot >= 1)
        {
            HandleSlotSelected(recentSlot, true);
            return;
        }

        HandleSlotSelected(1, false);
    }

    public void StartNewGame()
    {
        int targetSlot = SaveSystem.GetFirstEmptySlot();
        SaveSystem.DeleteSlot(targetSlot);
        HandleSlotSelected(targetSlot, false);
    }

    private void HandleSlotSelected(int slotIndex, bool hasExistingSave)
    {
        if (!isInMenu || isTransitioning) return;

        isTransitioning = true;
        SaveSystem.CurrentSlot = slotIndex;

        bool slotActuallyExists = hasExistingSave && SaveSystem.SlotExists(slotIndex);
        SaveData dataToLoad = slotActuallyExists ? SaveSystem.LoadSlotData(slotIndex) : null;

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (saveSlotsPanel != null) saveSlotsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        StartCoroutine(TransitionToPlayerPOV(dataToLoad));
    }

    private void HandleSlotDeleted(int slotIndex)
    {
        SaveSystem.DeleteSlot(slotIndex);
        RefreshAllSaveSlots();
    }

    private IEnumerator TransitionToPlayerPOV(SaveData dataToLoad)
    {
        if (dataToLoad != null)
        {
            SaveSystem.ApplySaveToScene(dataToLoad);
        }
        else
        {
            ResetSceneForNewGame();
        }

        if (mainCam != null && originalCamParent != null)
        {
            Vector3 startPos = mainCam.transform.position;
            Quaternion startRot = mainCam.transform.rotation;

            float elapsed = 0f;
            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);

                Vector3 targetPos = originalCamParent.TransformPoint(originalCamLocalPos);
                Quaternion targetRot = originalCamParent.rotation * originalCamLocalRot;

                mainCam.transform.position = Vector3.Lerp(startPos, targetPos, t);
                mainCam.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);

                yield return null;
            }

            mainCam.transform.SetParent(originalCamParent);
            mainCam.transform.localPosition = originalCamLocalPos;
            mainCam.transform.localRotation = originalCamLocalRot;
        }

        if (player != null && player.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.isKinematic = false;
        }

        if (playerMovementScript != null) playerMovementScript.enabled = true;
        if (smoothCameraLook != null)
        {
            smoothCameraLook.enabled = true;
            smoothCameraLook.isCameraLocked = false;
        }

        if (gameplayHUD != null) gameplayHUD.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (dataToLoad == null)
        {
            SaveSystem.SaveGame(SaveSystem.CurrentSlot);
            RefreshAllSaveSlots();
        }

        isTransitioning = false;
        isInMenu = false;
    }

    private void ResetSceneForNewGame()
    {
        SaveSystem.ClearPlayerInventory(player);
        SaveSystem.ClearAllCarsAndLooseParts();
        SaveSystem.RestoreInitialSceneSnapshot();

        if (hasCapturedInitialPlayerPose)
        {
            SaveSystem.SetPlayerTransform(initialPlayerPos, initialPlayerRot);
        }

        PCJobManager jobManager = PCJobManager.Instance != null
            ? PCJobManager.Instance
            : FindFirstObjectByType<PCJobManager>(FindObjectsInactive.Include);

        if (jobManager != null)
        {
            jobManager.ResetForNewGame();
        }
    }

    public void OpenSavesPanel()
    {
        RefreshAllSaveSlots();
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (saveSlotsPanel != null) saveSlotsPanel.SetActive(true);
    }

    public void BackToMainButtons()
    {
        if (saveSlotsPanel != null) saveSlotsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(true);
    }

    public void OpenSettingsFromMainMenu()
    {
        settingsOpenedFromPause = false;
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(false);
        if (saveSlotsPanel != null) saveSlotsPanel.SetActive(false);
        if (settingsPanel != null)
        {
            settingsPanel.transform.SetAsLastSibling();
            settingsPanel.SetActive(true);
        }
    }

    public void OpenSettingsFromPause()
    {
        settingsOpenedFromPause = true;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null)
        {
            settingsPanel.transform.SetAsLastSibling();
            settingsPanel.SetActive(true);
        }
    }

    public void CloseSettingsPanel()
    {
        PlayerPrefs.Save();
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (settingsOpenedFromPause && isPaused)
        {
            if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
        }
        else if (mainButtonsPanel != null)
        {
            mainButtonsPanel.SetActive(true);
        }
    }

    public void PauseGame()
    {
        if (isInMenu || isTransitioning) return;

        isPaused = true;
        if (saveGameButtonText != null)
        {
            saveGameButtonText.text = "SAVE GAME";
        }

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.transform.SetAsLastSibling();
            pauseMenuPanel.SetActive(true);
        }
        if (gameplayHUD != null) gameplayHUD.SetActive(false);

        if (playerMovementScript != null) playerMovementScript.enabled = false;
        if (smoothCameraLook != null)
        {
            smoothCameraLook.isCameraLocked = true;
            smoothCameraLook.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (gameplayHUD != null) gameplayHUD.SetActive(true);

        if (playerMovementScript != null) playerMovementScript.enabled = true;
        if (smoothCameraLook != null)
        {
            smoothCameraLook.enabled = true;
            smoothCameraLook.isCameraLocked = false;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SaveCurrentSlot()
    {
        SaveSystem.SaveGame(SaveSystem.CurrentSlot);
        RefreshAllSaveSlots();

        if (saveGameButtonText != null)
        {
            saveGameButtonText.text = "SAVED!";
        }
    }

    public void ReturnToMainMenu()
    {
        SaveSystem.SaveGame(SaveSystem.CurrentSlot);
        RefreshAllSaveSlots();
        EnterMenuPOV();
    }

    public void QuitGame()
    {
        PlayerPrefs.Save();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}