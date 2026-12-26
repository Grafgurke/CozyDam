using System.Collections;
using UnityEngine;
using NavMeshPlus.Components;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class UIManager : MonoBehaviour
{
    public TilemapPlacer tilemapPlacer;
    public GameObject buildOptions;
    public MarchGameVariables marchGameVariables;
    public Texture2D defaultCursor;
    public Image waterCoveredImage;
    public UnitSelection unitSelection;
    [Header("Preview Objects")]
    public GameObject closeBuildMenuButton;
    public GameObject openBuildMenuButton;
    public NavMeshSurface navMeshSurface;
    public GameObject roadPreviewObject;
    public GameObject damPreviewObject;
    public GameObject buildingPreviewObject;
    public GameObject unitPreviewObject;
    public GameObject farmPreviewObject;
    public GameObject TreePreviewObject;
    public GameObject groundPreviewObject;
    private AudioSource audioSource;
    [Header("Audio")]
    public AudioClip buildButtonSound;
    public AudioClip selectButtonSound;
    public AudioClip CancelButtonSound;
    [Header("MenuItems")]
    public GameObject menuItems;
    public GameObject settingsMenu;
    public CameraNavigation CameraNavigation;
    private bool settingsOpen = false;
    public bool menuScene = false;
    [Header("End Screen")]
    public GameObject endScreen;
    public TMPro.TextMeshProUGUI endText;
    private const string highscoreKey = "Highscore";
    private bool gameOver = false;
    private bool buildMenuOpen = false;
    private bool paused = false;
    private float gameSpeed = 1f;
    private float nextWaterCheck;
    private WaterHandler waterHandler;
    [Header("Game Speed")]
    public GameObject speedButton;
    public TMPro.TextMeshProUGUI speedText;
    public GameObject menuButton;

    // The four corner tiles are water from the start
    public int LandTiles => (marchGameVariables.maxX - marchGameVariables.minX + 1) * (marchGameVariables.maxY - marchGameVariables.minY + 1) - 4;
    public int SavedTiles => Mathf.Max(0, LandTiles - marchGameVariables.waterTilesCount);
    void Start()
    {
        // A restart from the end screen can otherwise load the scene while still paused
        Time.timeScale = 1;
        audioSource = GetComponent<AudioSource>();
        waterHandler = tilemapPlacer.GetComponent<WaterHandler>();
        nextWaterCheck = Time.time + 0.5f; // The border is still being set up
        marchGameVariables.waterTilesCount = 0;
        marchGameVariables.currentUnits = 0;
        marchGameVariables.possibleUnits = 3;
        marchGameVariables.food = 0;
        marchGameVariables.wood = 0;

        ShowSpeedButton(true);
        if(Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60; // Phones default to 30
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
        if(!menuScene && GameInput.UsingTouch)
        {
            StartCoroutine(ShowTouchHint());
        }
    }
    void Update()
    {
        // Share of the land that is flooded: white = all dry, red = all flooded
        float waterFraction = Mathf.Clamp01((float)marchGameVariables.waterTilesCount / LandTiles);
        waterCoveredImage.fillAmount = waterFraction;
        waterCoveredImage.color = Color.Lerp(Color.white, Color.red, waterFraction);

        // The game runs until the water has nowhere left to go
        if(!menuScene && !gameOver && Time.time >= nextWaterCheck)
        {
            nextWaterCheck = Time.time + 0.5f;
            if(!waterHandler.CanStillSpread())
            {
                EndGame();
            }
        }
        if(gameOver)
        {
            return;
        }
        // The back button of Android counts as escape
        Keyboard keyboard = Keyboard.current;
        if(keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !menuScene)
        {
            if(buildOptions.activeSelf)
            {
                CloseBuildMenu();
            }
            else
            {
                if(settingsOpen)
                {
                    CloseSettingsMenu();
                }
                else
                {
                    OpenSettingsMenu();
                }
            }
        }
        if(menuScene)
        {
            return;
        }
        if(buildMenuOpen || settingsOpen || keyboard == null)
        {
            return;
        }
        if(keyboard.digit1Key.wasPressedThisFrame)
        {
            SetGameSpeed(1);
        }
        if(keyboard.digit2Key.wasPressedThisFrame)
        {
            SetGameSpeed(2);
        }
        if(keyboard.digit3Key.wasPressedThisFrame)
        {
            SetGameSpeed(3);
        }
        if(keyboard.spaceKey.wasPressedThisFrame)
        {
            paused = !paused;
            UpdateTimeScale();
        }
    }

    private void SetGameSpeed(float speed)
    {
        gameSpeed = speed;
        paused = false;
        speedText.text = "Speed " + speed + "x";
        UpdateTimeScale();
    }
    private void ShowSpeedButton(bool show)
    {
        if(speedButton != null) // The main menu has none
        {
            speedButton.SetActive(show);
        }
        ShowMenuButton(show);
    }
    // Replaces the escape key on phones
    private void ShowMenuButton(bool show)
    {
        if(menuButton != null)
        {
            menuButton.SetActive(show && GameInput.UsingTouch);
        }
    }
    private IEnumerator ShowTouchHint()
    {
        TMPro.TextMeshProUGUI hint = CreateHint(-330f);
        hint.text = "Drag: move the map\nTap a beaver to select it\nThen tap an icon to start working";
        // Building has its own hint and buttons in this place
        float end = Time.unscaledTime + 12f;
        while(Time.unscaledTime < end && !unitSelection.isBuildingUnit)
        {
            yield return null;
        }
        Destroy(hint.gameObject);
    }
    public TMPro.TextMeshProUGUI CreateHint(float height)
    {
        TMPro.TextMeshProUGUI hint = Instantiate(endText, endScreen.transform.parent);
        hint.fontSize *= 0.6f;
        hint.raycastTarget = false;
        hint.rectTransform.anchoredPosition = new Vector2(0f, height);
        return hint;
    }
    // Called by the speed button
    public void ToggleGameSpeed()
    {
        audioSource.PlayOneShot(buildButtonSound);
        SetGameSpeed(gameSpeed > 1 ? 1 : 2);
        // A selected button would also be pressed by the space key, which pauses the game
        EventSystem.current.SetSelectedGameObject(null);
    }
    private void UpdateTimeScale()
    {
        bool stopped = gameOver || buildMenuOpen || settingsOpen || paused;
        Time.timeScale = stopped ? 0 : gameSpeed;
    }

    // Shows how much land was saved and keeps the best result
    public void EndGame()
    {
        if(gameOver)
        {
            return;
        }
        gameOver = true;
        UpdateTimeScale();
        unitSelection.inMenu = true;
        CameraNavigation.menuOpen = true;
        ShowSpeedButton(false);

        int highscore = PlayerPrefs.GetInt(highscoreKey, 0);
        bool newHighscore = SavedTiles > highscore;
        if(newHighscore)
        {
            highscore = SavedTiles;
            PlayerPrefs.SetInt(highscoreKey, highscore);
            PlayerPrefs.Save();
        }
        endText.text = "Land saved: " + SavedTiles + " / " + LandTiles + "\n"
            + (newHighscore ? "New highscore!" : "Highscore: " + highscore);
        endScreen.SetActive(true);
    }

    public void OpenBuildMenu()
    {
        unitSelection.isBuildingUnit = true;
        closeBuildMenuButton.SetActive(true);
        ShowMenuButton(false);
        openBuildMenuButton.SetActive(false);
        buildOptions.SetActive(true);
        audioSource.PlayOneShot(buildButtonSound);
        buildMenuOpen = true;
        UpdateTimeScale();
        //set cursor to default
        Cursor.SetCursor(defaultCursor, Vector2.zero, CursorMode.Auto);

    }
    public void CloseBuildMenu()
    {
        tilemapPlacer.StopPlacing();
        ShowMenuButton(true);
        unitSelection.isBuildingUnit = false;
        closeBuildMenuButton.SetActive(false);
        openBuildMenuButton.SetActive(true);
        buildOptions.SetActive(false);
        navMeshSurface.BuildNavMeshAsync();
        audioSource.PlayOneShot(buildButtonSound);
        buildMenuOpen = false;
        UpdateTimeScale();
    }

    public void BuildRoad()
    {
        if(marchGameVariables.wood < 5)
        {
            audioSource.PlayOneShot(CancelButtonSound);
            Debug.Log("Not enough wood");
            return;
        }
        audioSource.PlayOneShot(selectButtonSound);
        tilemapPlacer.StartPlacing(roadPreviewObject, TilemapPlacer.TileType.Road);
    }
    public void BuildDam()
    {
        if(marchGameVariables.wood < 50)
        {
            audioSource.PlayOneShot(CancelButtonSound);
            Debug.Log("Not enough wood");
            return;
        }
        else
        {
            audioSource.PlayOneShot(selectButtonSound);
            tilemapPlacer.StartPlacing(damPreviewObject, TilemapPlacer.TileType.Dam);
        }

    }

    public void BuildBuidling()
    {
        if(marchGameVariables.wood < 20 || marchGameVariables.food < 10)
        {
            audioSource.PlayOneShot(CancelButtonSound);
            Debug.Log("Not enough wood");
            return;
        }
        else
        {
            audioSource.PlayOneShot(selectButtonSound);
            tilemapPlacer.StartPlacing(buildingPreviewObject, TilemapPlacer.TileType.Building);
        }
    }
    public void BuildUnit()
    {
        if(marchGameVariables.food < 20 || marchGameVariables.currentUnits >= marchGameVariables.possibleUnits)
        {
            audioSource.PlayOneShot(CancelButtonSound);
            Debug.Log("Not enough food");
            return;
        }
        else if(marchGameVariables.food >= 0 && marchGameVariables.currentUnits < marchGameVariables.possibleUnits)
        {
            audioSource.PlayOneShot(selectButtonSound);
            tilemapPlacer.StartPlacing(unitPreviewObject, TilemapPlacer.TileType.Unit);
        }
    }
    public void BuildFarm()
    {
        if(marchGameVariables.wood < 20)
        {
            audioSource.PlayOneShot(CancelButtonSound);
            Debug.Log("Not enough wood");
            return;
        }
        else
        {
            audioSource.PlayOneShot(selectButtonSound);
            tilemapPlacer.StartPlacing(farmPreviewObject, TilemapPlacer.TileType.Farm);
        }
    }
    public void BuildGround()
    {
        audioSource.PlayOneShot(selectButtonSound);
        tilemapPlacer.StartPlacing(groundPreviewObject, TilemapPlacer.TileType.Ground);
    }
    public void BuildTree()
    {
        if(marchGameVariables.food < TilemapPlacer.treeFoodCost)
        {
            audioSource.PlayOneShot(CancelButtonSound);
            Debug.Log("Not enough food");
            return;
        }
        audioSource.PlayOneShot(selectButtonSound);
        tilemapPlacer.StartPlacing(TreePreviewObject, TilemapPlacer.TileType.Tree);
    }
    public void ExitGame()
    {
        audioSource.PlayOneShot(selectButtonSound);
        Application.Quit();
    }
    public void StartGame()
    {
        audioSource.PlayOneShot(selectButtonSound);
        Time.timeScale = 1;
        SceneManager.LoadScene(1);
    }
    public void OpenSettingsMenu()
    {
        unitSelection.inMenu = true;
        ShowSpeedButton(false);
        closeBuildMenuButton.SetActive(false);
        openBuildMenuButton.SetActive(false);
        buildOptions.SetActive(false);
        CameraNavigation.menuOpen = true;
        audioSource.PlayOneShot(selectButtonSound);
        menuItems.SetActive(true);
        settingsMenu.SetActive(false);
        settingsOpen = true;
        UpdateTimeScale();
        CameraNavigation.CenterCamera();
    }
    public void CloseSettingsMenu()
    {
        unitSelection.inMenu = false;
        CameraNavigation.menuOpen = false;
        settingsOpen = false;
        ShowSpeedButton(true);
        openBuildMenuButton.SetActive(true);
        closeBuildMenuButton.SetActive(false);
        buildOptions.SetActive(false);
        menuItems.SetActive(false);
        settingsMenu.SetActive(false);
        audioSource.PlayOneShot(selectButtonSound);
        UpdateTimeScale();
    }
    public void OpenAudioSettings()
    {
        audioSource.PlayOneShot(selectButtonSound);
        menuItems.SetActive(false);
        settingsMenu.SetActive(true);  
    }
    public void CloseAudioSettings()
    {
        audioSource.PlayOneShot(selectButtonSound);
        menuItems.SetActive(true);
        settingsMenu.SetActive(false);
        CameraNavigation.UpdatePanSpeed();
    }
    public void RestartGame()
    {
        SceneManager.LoadScene(1);
        Time.timeScale = 1;
    }
}
