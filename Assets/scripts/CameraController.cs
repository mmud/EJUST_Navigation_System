// CameraController.cs - Place in Scripts/Camera/
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Orbit Settings")]
    public Transform orbitCenter;
    public float orbitDistance = 50f;

    [Header("Rotation Settings")]
    public float rotationSpeed = 5f;
    public float autoRotateSpeed = 10f;
    public bool enableAutoRotate = false;

    [Header("Zoom Settings")]
    public float zoomSpeed = 5f;
    public float minZoom = 10f;
    public float maxZoom = 100f;

    [Header("Pan Settings")]
    public float panSpeed = 0.5f;
    public Vector2 panLimit = new Vector2(50f, 50f);

    [Header("Smoothing")]
    public float rotationSmoothTime = 0.1f;
    public float zoomSmoothTime = 0.1f;
    public bool smoothPanning = false;
    public float panSmoothTime = 0.05f;

    // Direct values (no smoothing needed for rotation)
    private float rotationX = 0f;
    private float rotationY = 45f;

    // Smoothed values
    private float currentZoom;
    private Vector3 currentPan = Vector3.zero;

    // Target values
    private float targetZoom;
    private Vector3 targetPan = Vector3.zero;

    // Velocities (only for zoom and pan)
    private float zoomVelocity;
    private Vector3 panVelocity;

    // Input states
    private Vector3 lastMousePosition;
    private bool isDragging = false;
    private bool isPanning = false;

    // Touch input
    private Vector2 prevTouchPos0;
    private Vector2 prevTouchPos1;
    private float initialTouchDistance;

    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        currentZoom = targetZoom = orbitDistance;

        if (!orbitCenter)
        {
            GameObject center = new GameObject("MapCenter");
            center.transform.position = Vector3.zero;
            orbitCenter = center.transform;
        }

        UpdateCameraPosition();
    }

    void LateUpdate()
    {
        HandleMouseInput();
        HandleTouchInput();

        if (enableAutoRotate && !isDragging && !isPanning && Input.touchCount == 0)
        {
            rotationX += autoRotateSpeed * Time.deltaTime;
            rotationX = rotationX % 360f; // Keep rotation in 0-360 range
        }

        ApplySmoothing();
        UpdateCameraPosition();
    }

    void HandleMouseInput()
    {
        // Zoom with scroll wheel
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            targetZoom -= scroll * zoomSpeed * 10f;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        // Rotation with left mouse button
        if (Input.GetMouseButtonDown(0))
        {
            RaycastHit hit;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);

            if (!Physics.Raycast(ray, out hit, Mathf.Infinity, LayerMask.GetMask("Buildings")))
            {
                isDragging = true;
                lastMousePosition = Input.mousePosition;
            }
        }

        if (Input.GetMouseButton(0) && isDragging)
        {
            Vector3 delta = Input.mousePosition - lastMousePosition;

            // Direct rotation update (no smoothing to avoid glitches)
            rotationX += delta.x * rotationSpeed * 0.5f;
            rotationY -= delta.y * rotationSpeed * 0.5f;

            // Clamp vertical rotation
            rotationY = Mathf.Clamp(rotationY, 10f, 80f);

            // Normalize horizontal rotation
            if (rotationX > 360f) rotationX -= 360f;
            if (rotationX < 0f) rotationX += 360f;

            lastMousePosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }

        // Pan with right mouse button
        if (Input.GetMouseButtonDown(1))
        {
            isPanning = true;
            lastMousePosition = Input.mousePosition;
        }

        if (Input.GetMouseButton(1) && isPanning)
        {
            Vector3 delta = Input.mousePosition - lastMousePosition;

            // Calculate pan based on current camera orientation
            Vector3 right = transform.right;
            Vector3 forward = Vector3.Cross(right, Vector3.up).normalized;

            float zoomFactor = currentZoom / 50f;
            Vector3 panDelta = (-right * delta.x + -forward * delta.y) * panSpeed * zoomFactor * 0.01f;

            targetPan += panDelta;

            // Clamp pan within limits
            targetPan.x = Mathf.Clamp(targetPan.x, -panLimit.x, panLimit.x);
            targetPan.z = Mathf.Clamp(targetPan.z, -panLimit.y, panLimit.y);

            lastMousePosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(1))
        {
            isPanning = false;
        }
    }

    void HandleTouchInput()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                RaycastHit hit;
                Ray ray = cam.ScreenPointToRay(touch.position);

                if (!Physics.Raycast(ray, out hit, Mathf.Infinity, LayerMask.GetMask("Buildings")))
                {
                    isDragging = true;
                    prevTouchPos0 = touch.position;
                }
            }
            else if (touch.phase == TouchPhase.Moved && isDragging)
            {
                Vector2 delta = touch.position - prevTouchPos0;

                // Direct rotation update
                rotationX += delta.x * rotationSpeed * 0.1f;
                rotationY -= delta.y * rotationSpeed * 0.1f;

                // Clamp and normalize
                rotationY = Mathf.Clamp(rotationY, 10f, 80f);
                if (rotationX > 360f) rotationX -= 360f;
                if (rotationX < 0f) rotationX += 360f;

                prevTouchPos0 = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended)
            {
                isDragging = false;
            }
        }
        else if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
            {
                initialTouchDistance = Vector2.Distance(touch0.position, touch1.position);
                prevTouchPos0 = touch0.position;
                prevTouchPos1 = touch1.position;
                isDragging = false;
            }
            else if (touch0.phase == TouchPhase.Moved || touch1.phase == TouchPhase.Moved)
            {
                // Pinch zoom
                float currentDistance = Vector2.Distance(touch0.position, touch1.position);
                float delta = (currentDistance - initialTouchDistance) * 0.01f;

                targetZoom -= delta * zoomSpeed;
                targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);

                initialTouchDistance = currentDistance;

                // Two finger pan
                Vector2 touchDelta0 = touch0.position - prevTouchPos0;
                Vector2 touchDelta1 = touch1.position - prevTouchPos1;
                Vector2 panDelta = (touchDelta0 + touchDelta1) * 0.5f;

                Vector3 right = transform.right;
                Vector3 forward = Vector3.Cross(right, Vector3.up).normalized;

                float zoomFactor = currentZoom / 50f;
                Vector3 worldPanDelta = (-right * panDelta.x + forward * panDelta.y) * panSpeed * zoomFactor * 0.001f;

                targetPan += worldPanDelta;
                targetPan.x = Mathf.Clamp(targetPan.x, -panLimit.x, panLimit.x);
                targetPan.z = Mathf.Clamp(targetPan.z, -panLimit.y, panLimit.y);

                prevTouchPos0 = touch0.position;
                prevTouchPos1 = touch1.position;
            }
        }
    }

    void ApplySmoothing()
    {
        // Only smooth zoom and pan, not rotation
        currentZoom = Mathf.SmoothDamp(currentZoom, targetZoom, ref zoomVelocity, zoomSmoothTime);

        // Pan smoothing
        if (isPanning && !smoothPanning)
        {
            currentPan = targetPan;
        }
        else
        {
            currentPan = Vector3.SmoothDamp(currentPan, targetPan, ref panVelocity, panSmoothTime);
        }
    }

    void UpdateCameraPosition()
    {
        // Use direct rotation values (no smoothing)
        Quaternion rotation = Quaternion.Euler(rotationY, rotationX, 0);

        // Calculate position
        Vector3 centerPos = orbitCenter.position + currentPan;
        Vector3 offset = rotation * new Vector3(0, 0, -currentZoom);

        transform.position = centerPos + offset;
        transform.rotation = rotation;
    }

    public void FocusOnBuilding(Transform target, float zoomLevel = 20f)
    {
        StopAllCoroutines();
        StartCoroutine(SmoothFocusCoroutine(target.position, zoomLevel));
    }

    public void ResetCamera()
    {
        StopAllCoroutines();
        StartCoroutine(ResetCameraCoroutine());
    }

    System.Collections.IEnumerator SmoothFocusCoroutine(Vector3 targetPos, float targetZoomLevel)
    {
        float duration = 1.5f;
        float elapsed = 0;

        Vector3 startPan = targetPan;
        float startZoom = targetZoom;
        float startRotX = rotationX;
        float startRotY = rotationY;

        // Calculate target pan offset
        Vector3 targetPanOffset = targetPos - orbitCenter.position;
        targetPanOffset.y = 0;

        // Clamp target pan
        targetPanOffset.x = Mathf.Clamp(targetPanOffset.x, -panLimit.x, panLimit.x);
        targetPanOffset.z = Mathf.Clamp(targetPanOffset.z, -panLimit.y, panLimit.y);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / duration);

            targetPan = Vector3.Lerp(startPan, targetPanOffset, t);
            targetZoom = Mathf.Lerp(startZoom, targetZoomLevel, t);

            // Optional: also animate rotation to a nice viewing angle
            rotationX = Mathf.LerpAngle(startRotX, 45f, t);
            rotationY = Mathf.Lerp(startRotY, 45f, t);

            yield return null;
        }

        targetPan = targetPanOffset;
        targetZoom = targetZoomLevel;
        rotationX = 45f;
        rotationY = 45f;
    }

    System.Collections.IEnumerator ResetCameraCoroutine()
    {
        float duration = 1f;
        float elapsed = 0;

        Vector3 startPan = targetPan;
        float startZoom = targetZoom;
        float startRotX = rotationX;
        float startRotY = rotationY;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / duration);

            targetPan = Vector3.Lerp(startPan, Vector3.zero, t);
            targetZoom = Mathf.Lerp(startZoom, orbitDistance, t);
            rotationX = Mathf.LerpAngle(startRotX, 0f, t);
            rotationY = Mathf.Lerp(startRotY, 45f, t);

            yield return null;
        }

        targetPan = Vector3.zero;
        targetZoom = orbitDistance;
        rotationX = 0f;
        rotationY = 45f;
    }

    // Public methods for external control
    public void SetZoom(float zoom)
    {
        targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);
    }

    public void SetRotation(float x, float y)
    {
        rotationX = x % 360f;
        rotationY = Mathf.Clamp(y, 10f, 80f);
    }

    public void SetPan(Vector3 pan)
    {
        targetPan = pan;
        targetPan.x = Mathf.Clamp(targetPan.x, -panLimit.x, panLimit.x);
        targetPan.z = Mathf.Clamp(targetPan.z, -panLimit.y, panLimit.y);
    }

    public float GetCurrentZoom() => currentZoom;
    public Vector3 GetCurrentPan() => currentPan;
    public Vector2 GetCurrentRotation() => new Vector2(rotationX, rotationY);

    // Helper method to get world position under mouse/touch
    public Vector3? GetWorldPositionUnderPointer()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, ~LayerMask.GetMask("Buildings")))
        {
            return hit.point;
        }

        // If no hit, calculate ground intersection
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
        float distance;
        if (groundPlane.Raycast(ray, out distance))
        {
            return ray.GetPoint(distance);
        }

        return null;
    }
}