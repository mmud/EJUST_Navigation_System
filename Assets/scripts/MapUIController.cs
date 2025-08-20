using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MapUIController : MonoBehaviour
{
    [Header("UI References")]
    public Dropdown mapDropdown;
    public Button resetCameraButton;
    public Text infoText;
    public GameObject buildingInfoPanel;
    public Text buildingNameText;
    public Text distanceText;

    [Header("Map Management")]
    public List<MapData> availableMaps;
    public GameObject currentMapObject;

    [System.Serializable]
    public class MapData
    {
        public string mapName;
        public GameObject mapPrefab;
        public Vector3 cameraPosition = new Vector3(0, 50, -50);
        public float defaultZoom = 50f;
    }

    private CameraController cameraController;
    private NavigationManager navManager;

    void Start()
    {
        cameraController = Camera.main.GetComponent<CameraController>();
        navManager = NavigationManager.Instance;

        SetupUI();
        LoadMap(0); // Load first map by default
    }

    void SetupUI()
    {
        // Populate dropdown
        mapDropdown.ClearOptions();
        List<string> options = new List<string>();

        foreach (var map in availableMaps)
        {
            options.Add(map.mapName);
        }
        mapDropdown.AddOptions(options);
        mapDropdown.onValueChanged.AddListener(OnMapSelected);

        // Setup buttons
        resetCameraButton.onClick.AddListener(() => cameraController.ResetCamera());

        // Hide building info initially
        if (buildingInfoPanel)
            buildingInfoPanel.SetActive(false);

        // Subscribe to building events
        BuildingController.OnAnyBuildingClicked += OnBuildingSelected;
        BuildingController.OnAnyBuildingHovered += OnBuildingHovered;
    }

    void OnMapSelected(int index)
    {
        LoadMap(index);
    }

    void LoadMap(int index)
    {
        if (index < 0 || index >= availableMaps.Count) return;

        // Destroy current map
        if (currentMapObject)
            Destroy(currentMapObject);

        // Clear navigation
        navManager.ClearPath();

        // Hide building info panel
        if (buildingInfoPanel)
            buildingInfoPanel.SetActive(false);

        // Load new map
        MapData mapData = availableMaps[index];
        currentMapObject = Instantiate(mapData.mapPrefab);

        // Update camera
        cameraController.SetZoom(mapData.defaultZoom);
        cameraController.ResetCamera();

        // Update info text
        UpdateInfoText($"Loaded: {mapData.mapName}");
    }

    void OnBuildingSelected(BuildingController building)
    {
        if (!building) return;

        // Show building info panel
        if (buildingInfoPanel)
        {
            buildingInfoPanel.SetActive(true);
            buildingNameText.text = building.buildingName;

            // Calculate distance
            if (navManager.userLocation)
            {
                float distance = Vector3.Distance(navManager.userLocation.position, building.transform.position);
                distanceText.text = $"Distance: {distance:F1}m";

                // Estimate walking time (average walking speed: 1.4 m/s)
                float walkingTime = distance / 1.4f;
                distanceText.text += $"\nWalking time: {Mathf.CeilToInt(walkingTime / 60)}min";
            }
            else
            {
                distanceText.text = "Set your location first";
            }
        }

        UpdateInfoText($"Selected: {building.buildingName}");
    }

    void OnBuildingHovered(BuildingController building)
    {
        if (!building || building.GetComponent<BuildingController>().isSelected) return;

        // Show temporary info when hovering
        UpdateInfoText($"Hover: {building.buildingName}");
    }

    void UpdateInfoText(string message)
    {
        if (infoText)
        {
            infoText.text = message;
            // Auto-hide after 3 seconds
            CancelInvoke(nameof(ClearInfoText));
            Invoke(nameof(ClearInfoText), 3f);
        }
    }

    void ClearInfoText()
    {
        if (infoText)
            infoText.text = "Tap on a building to navigate";
    }

    public void HideBuildingInfo()
    {
        if (buildingInfoPanel)
            buildingInfoPanel.SetActive(false);
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        BuildingController.OnAnyBuildingClicked -= OnBuildingSelected;
        BuildingController.OnAnyBuildingHovered -= OnBuildingHovered;

        if (mapDropdown)
            mapDropdown.onValueChanged.RemoveListener(OnMapSelected);

        if (resetCameraButton)
            resetCameraButton.onClick.RemoveAllListeners();
    }
}