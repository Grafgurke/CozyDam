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
        if(Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !menuScene)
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
        if(buildMenuOpen || settingsOpen)
        {
            return;
        }
        if(Input.GetKeyDown(KeyCode.Alpha1))
        {
            SetGameSpeed(1);
        }
        if(Input.GetKeyDown(KeyCode.Alpha2))
        {
            SetGameSpeed(2);
        }
        if(Input.GetKeyDown(KeyCode.Alpha3))
        {
            SetGameSpeed(3);
        }
        if(Input.GetKeyDown(KeyCode.Space))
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
        tilemapPlacer.isBuilding = false;
        unitSelection.isBuildingUnit = false;
        closeBuildMenuButton.SetActive(false);
        openBuildMenuButton.SetActive(true);
        roadPreviewObject.SetActive(false);
        damPreviewObject.SetActive(false);
        TreePreviewObject.SetActive(false);
        buildOptions.SetActive(false);
        navMeshSurface.BuildNavMeshAsync();
        farmPreviewObject.SetActive(false);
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
        tilemapPlacer.isBuilding = true;
        roadPreviewObject.SetActive(true);
        tilemapPlacer.previewObject = roadPreviewObject;
        tilemapPlacer.tileType = TilemapPlacer.TileType.Road;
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
            tilemapPlacer.isBuilding = true;
            damPreviewObject.SetActive(true);
            tilemapPlacer.previewObject = damPreviewObject;
            tilemapPlacer.tileType = TilemapPlacer.TileType.Dam;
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
            tilemapPlacer.isBuilding = true;
            buildingPreviewObject.SetActive(true);
            tilemapPlacer.previewObject = buildingPreviewObject;
            tilemapPlacer.tileType = TilemapPlacer.TileType.Building;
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
            tilemapPlacer.isBuilding = true;
            unitPreviewObject.SetActive(true);
            tilemapPlacer.previewObject = unitPreviewObject;
            tilemapPlacer.tileType = TilemapPlacer.TileType.Unit;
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
            tilemapPlacer.isBuilding = true;
            farmPreviewObject.SetActive(true);
            tilemapPlacer.previewObject = farmPreviewObject;
            tilemapPlacer.tileType = TilemapPlacer.TileType.Farm;
        }
    }
    public void BuildGround()
    {
        audioSource.PlayOneShot(selectButtonSound);
        tilemapPlacer.isBuilding = true;
        groundPreviewObject.SetActive(true);
        tilemapPlacer.previewObject = groundPreviewObject;
        tilemapPlacer.tileType = TilemapPlacer.TileType.Ground;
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
        tilemapPlacer.isBuilding = true;
        TreePreviewObject.SetActive(true);
        tilemapPlacer.previewObject = TreePreviewObject;
        tilemapPlacer.tileType = TilemapPlacer.TileType.Tree;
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
