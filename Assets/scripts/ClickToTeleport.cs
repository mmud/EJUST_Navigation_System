using UnityEngine;

public class ClickToTeleport : MonoBehaviour
{
    [Header("Teleport Settings")]
    [SerializeField] private float yOffset = 0.5f;
    [SerializeField] private int targetLayer = 10; // Ground layer

    [Header("Double Click Settings")]
    [SerializeField] private float doubleClickTime = 0.3f; // Max time between clicks
    [SerializeField] private float doubleClickMaxDistance = 50f; // Max pixel distance between clicks

    private Camera mainCamera;
    private float lastClickTime = 0f;
    private Vector3 lastClickPosition;

    void Start()
    {
        // Cache the main camera reference
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("Main Camera not found!");
        }
    }

    void Update()
    {
        // Check for mouse click or touch
        if (Input.GetMouseButtonDown(0)) // Left mouse button or first touch
        {
            HandleClick();
        }
    }

    void HandleClick()
    {
        Vector3 currentClickPosition;

        // Get current click/touch position
        if (Input.touchCount > 0)
        {
            currentClickPosition = Input.GetTouch(0).position;
        }
        else
        {
            currentClickPosition = Input.mousePosition;
        }

        // Check if this is a double click
        float timeSinceLastClick = Time.time - lastClickTime;
        float distanceFromLastClick = Vector3.Distance(currentClickPosition, lastClickPosition);

        if (timeSinceLastClick <= doubleClickTime && distanceFromLastClick <= doubleClickMaxDistance)
        {
            // This is a double click!
            TeleportToClickPosition(currentClickPosition);

            // Reset to prevent triple click
            lastClickTime = 0f;
        }
        else
        {
            // This is the first click
            lastClickTime = Time.time;
            lastClickPosition = currentClickPosition;
        }
    }

    void TeleportToClickPosition(Vector3 screenPosition)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;

        // Cast ray and check if it hits something on the ground layer
        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            if (hit.collider.gameObject.layer == targetLayer)
            {
                // Instantly change position to where we clicked
                Vector3 newPosition = hit.point;
                newPosition.y += yOffset; // Add offset to prevent clipping

                transform.position = newPosition;

            }
        }
    }


}