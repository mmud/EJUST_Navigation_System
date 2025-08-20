using UnityEngine;

public class ClickToTeleport : MonoBehaviour
{
    private float yOffset = 0.5f;

    private Camera mainCamera;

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
            TeleportToClickPosition();
        }
    }

    void TeleportToClickPosition()
    {
        Ray ray;

        // Handle both mouse and touch input
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            ray = mainCamera.ScreenPointToRay(Input.GetTouch(0).position);
        }
        else
        {
            ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        }

        RaycastHit hit;

        // Cast ray and check if it hits something on the ground layer
        if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        {
            if (hit.collider.gameObject.layer == 10)
            {
                // Instantly change position to where we clicked
                Vector3 newPosition = hit.point;
                newPosition.y += yOffset; // Add offset to prevent clipping

                transform.position = newPosition;
            }
        }
    }
}