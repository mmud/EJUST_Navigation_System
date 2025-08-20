using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class BuildingController : MonoBehaviour
{
    [Header("Building Info")]
    public string buildingName = "Building B7";
    public string buildingID = "B7";

    // CHANGED: From single entrance to list of entrances
    [Header("Entrance Points")]
    public List<Transform> entrancePoints = new List<Transform>(); // Multiple entrances

    [Header("Visual Feedback")]
    public Material normalMaterial;
    public Material highlightMaterial;
    public Material selectedMaterial;

    [Header("Events")]
    public UnityEvent<BuildingController> OnBuildingClicked;
    public UnityEvent<BuildingController> OnBuildingHovered;

    // Add static event for global access
    public static event System.Action<BuildingController> OnAnyBuildingClicked;
    public static event System.Action<BuildingController> OnAnyBuildingHovered;

    private Renderer buildingRenderer;
    public bool isSelected = false;
    private bool isHovered = false;

    void Start()
    {
        buildingRenderer = GetComponentInChildren<Renderer>();
        if (!buildingRenderer)
            buildingRenderer = GetComponent<Renderer>();

        if (!normalMaterial && buildingRenderer)
            normalMaterial = buildingRenderer.material;

        // Create default entrance if none exist
        if (entrancePoints.Count == 0)
        {
            GameObject entrance = new GameObject("Entrance");
            entrance.transform.SetParent(transform);
            entrance.transform.localPosition = Vector3.forward * 5f;
            entrancePoints.Add(entrance.transform);
        }
    }

    // NEW METHOD: Get nearest entrance to a position
    public Transform GetNearestEntrance(Vector3 fromPosition)
    {
        if (entrancePoints.Count == 0) return transform; // Fallback to building center

        Transform nearest = entrancePoints[0];
        float minDistance = float.MaxValue;

        foreach (Transform entrance in entrancePoints)
        {
            if (entrance == null) continue;

            float distance = Vector3.Distance(fromPosition, entrance.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = entrance;
            }
        }

        return nearest;
    }

    void OnMouseEnter()
    {
        if (!isSelected)
        {
            isHovered = true;
            SetMaterial(highlightMaterial);
            OnBuildingHovered?.Invoke(this);
            OnAnyBuildingHovered?.Invoke(this);
        }
    }

    void OnMouseExit()
    {
        isHovered = false;
        if (!isSelected)
            SetMaterial(normalMaterial);
    }

    void OnMouseDown()
    {
        // Notify navigation system
        NavigationManager.Instance.SetDestination(this);

        // Update selection state
        SetSelected(true);
        OnBuildingClicked?.Invoke(this);
        OnAnyBuildingClicked?.Invoke(this);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (selected)
        {
            SetMaterial(selectedMaterial);
            // Deselect other buildings
            foreach (var building in FindObjectsOfType<BuildingController>())
            {
                if (building != this)
                    building.SetSelected(false);
            }
        }
        else
        {
            SetMaterial(normalMaterial);
        }
    }

    void SetMaterial(Material mat)
    {
        if (buildingRenderer && mat)
            buildingRenderer.material = mat;
    }

    void OnDestroy()
    {
        if (FindObjectsOfType<BuildingController>().Length <= 1)
        {
            OnAnyBuildingClicked = null;
            OnAnyBuildingHovered = null;
        }
    }
}