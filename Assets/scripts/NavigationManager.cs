using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System.Collections;

public class NavigationManager : MonoBehaviour
{
    public static NavigationManager Instance;

    [Header("Navigation Settings")]
    public Transform userLocation;
    public GameObject userMarkerPrefab;
    public LineRenderer pathRenderer;
    public float pathWidth = 0.5f;
    public Material pathMaterial;
    public float userMovementThreshold = 0.5f;
    public float pathUpdateInterval = 0.1f; // How often to check for updates

    [Header("Path Visualization")]
    public bool animatePath = true;
    public float pathAnimationSpeed = 2f;
    public GameObject pathNodePrefab;
    public float pathHeightOffset = 0.1f; // Height above the navmesh

    private NavMeshPath currentPath;
    private BuildingController currentDestination;
    private List<GameObject> pathNodes = new List<GameObject>();
    private Vector3 lastUserPosition;
    private Coroutine pathAnimationCoroutine;
    private float lastPathUpdate;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Setup path renderer
        if (!pathRenderer)
        {
            GameObject pathObj = new GameObject("PathRenderer");
            pathRenderer = pathObj.AddComponent<LineRenderer>();
        }

        SetupPathRenderer();

        // Create user marker
        if (!userLocation)
        {
            GameObject userObj = Instantiate(userMarkerPrefab ?? CreateDefaultUserMarker());
            userObj.name = "UserLocation";
            userLocation = userObj.transform;

            // Place user on NavMesh
            NavMeshHit hit;
            if (NavMesh.SamplePosition(new Vector3(10, 0, -10), out hit, 10f, NavMesh.AllAreas))
            {
                userLocation.position = hit.position;
            }
            else
            {
                userLocation.position = new Vector3(10, 0.5f, -10);
            }
        }

        lastUserPosition = userLocation.position;
        currentPath = new NavMeshPath();
    }

    void Update()
    {
        // Update path when user moves
        if (userLocation && currentDestination && Time.time - lastPathUpdate > pathUpdateInterval)
        {
            float distanceMoved = Vector3.Distance(userLocation.position, lastUserPosition);

            if (distanceMoved > userMovementThreshold)
            {
                lastUserPosition = userLocation.position;
                lastPathUpdate = Time.time;
                UpdateNavMeshPath();
            }
        }
    }

    void SetupPathRenderer()
    {
        pathRenderer.startWidth = pathWidth;
        pathRenderer.endWidth = pathWidth;
        pathRenderer.material = pathMaterial ?? new Material(Shader.Find("Sprites/Default"));
        pathRenderer.startColor = new Color(0.2f, 0.4f, 0.8f, 0.8f);
        pathRenderer.endColor = new Color(0.2f, 0.4f, 0.8f, 0.8f);
        pathRenderer.positionCount = 0;
        pathRenderer.useWorldSpace = true;

        // Make sure line renderer uses world space
        pathRenderer.alignment = LineAlignment.View;
    }

    GameObject CreateDefaultUserMarker()
    {
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.transform.localScale = new Vector3(2f, 0.5f, 2f);
        Renderer rend = marker.GetComponent<Renderer>();
        rend.material.color = Color.red;
        return marker;
    }

    public void SetDestination(BuildingController building)
    {
        if (!building || !userLocation) return;

        currentDestination = building;
        lastUserPosition = userLocation.position;
        UpdateNavMeshPath();
    }

    void UpdateNavMeshPath()
    {
        if (!currentDestination || !userLocation) return;

        // Get valid positions on NavMesh
        NavMeshHit startHit, endHit;
        Vector3 startPos = userLocation.position;

        // CHANGED: Get nearest entrance instead of using entrancePoint
        Transform nearestEntrance = currentDestination.GetNearestEntrance(userLocation.position);
        Vector3 endPos = nearestEntrance.position;

        // Sample positions on NavMesh
        if (!NavMesh.SamplePosition(startPos, out startHit, 5f, NavMesh.AllAreas))
        {
            Debug.LogWarning("Could not find start position on NavMesh");
            return;
        }

        if (!NavMesh.SamplePosition(endPos, out endHit, 5f, NavMesh.AllAreas))
        {
            Debug.LogWarning("Could not find end position on NavMesh");
            return;
        }
        currentPath.ClearCorners();
        if (NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, currentPath))
        {
            if (currentPath.status == NavMeshPathStatus.PathComplete)
            {
                DrawNavMeshPath();
            }
            else if (currentPath.status == NavMeshPathStatus.PathPartial)
            {
                Debug.LogWarning("Path is partial - destination might be unreachable");
                DrawNavMeshPath(); // Draw partial path anyway
            }
            else
            {
                Debug.LogWarning("Path invalid: " + currentPath.status);
            }
        }
        else
        {
            Debug.LogWarning("Failed to calculate path");
        }
    }

    void DrawNavMeshPath()
    {
        // Clear previous visuals
        ClearPathVisuals();

        if (currentPath.corners.Length < 2) return;

        // Set line renderer points
        pathRenderer.positionCount = currentPath.corners.Length;

        for (int i = 0; i < currentPath.corners.Length; i++)
        {
            Vector3 corner = currentPath.corners[i];
            corner.y += pathHeightOffset; // Raise slightly above ground
            pathRenderer.SetPosition(i, corner);
        }

        // Create path nodes if prefab exists
        if (pathNodePrefab)
        {
            StartCoroutine(AnimatePathNodes());
        }

        // Start path animation
        if (animatePath && pathAnimationCoroutine == null)
        {
            pathAnimationCoroutine = StartCoroutine(AnimatePath());
        }
    }

    void ClearPathVisuals()
    {
        // Clear nodes
        foreach (var node in pathNodes)
        {
            if (node) Destroy(node);
        }
        pathNodes.Clear();
    }

    IEnumerator AnimatePath()
    {
        if (!pathRenderer.material.HasProperty("_MainTex"))
        {
            yield break;
        }

        float offset = 0f;
        while (pathRenderer.positionCount > 0 && currentDestination != null)
        {
            offset += Time.deltaTime * pathAnimationSpeed;
            pathRenderer.material.SetTextureOffset("_MainTex", new Vector2(-offset, 0));
            yield return null;
        }
    }

    IEnumerator AnimatePathNodes()
    {
        if (currentPath.corners.Length < 2) yield break;

        float nodeSpacing = 2f;
        float pathLength = GetPathLength();
        int nodeCount = Mathf.Max(2, Mathf.FloorToInt(pathLength / nodeSpacing));

        for (int i = 0; i < nodeCount; i++)
        {
            if (currentDestination == null) break;

            float t = (float)i / (nodeCount - 1);
            Vector3 position = GetPointAlongPath(t);
            position.y += pathHeightOffset + 0.1f; // Slightly higher than line

            GameObject node = Instantiate(pathNodePrefab, position, Quaternion.identity);
            node.transform.SetParent(transform);
            pathNodes.Add(node);

            // Animate node appearance
            node.transform.localScale = Vector3.zero;
            StartCoroutine(ScaleNode(node.transform));

            yield return new WaitForSeconds(0.05f);
        }
    }

    float GetPathLength()
    {
        float length = 0f;
        for (int i = 1; i < currentPath.corners.Length; i++)
        {
            length += Vector3.Distance(currentPath.corners[i - 1], currentPath.corners[i]);
        }
        return length;
    }

    Vector3 GetPointAlongPath(float normalizedDistance)
    {
        if (currentPath.corners.Length < 2) return userLocation.position;

        float targetDistance = GetPathLength() * normalizedDistance;
        float currentDistance = 0f;

        for (int i = 1; i < currentPath.corners.Length; i++)
        {
            float segmentLength = Vector3.Distance(currentPath.corners[i - 1], currentPath.corners[i]);

            if (currentDistance + segmentLength >= targetDistance)
            {
                float t = (targetDistance - currentDistance) / segmentLength;
                return Vector3.Lerp(currentPath.corners[i - 1], currentPath.corners[i], t);
            }

            currentDistance += segmentLength;
        }

        return currentPath.corners[currentPath.corners.Length - 1];
    }

    IEnumerator ScaleNode(Transform node)
    {
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration && node != null)
        {
            elapsed += Time.deltaTime;
            float scale = Mathf.Lerp(0f, 1f, elapsed / duration);
            node.localScale = Vector3.one * scale;
            yield return null;
        }
    }

    public void ClearPath()
    {
        // Stop animation
        if (pathAnimationCoroutine != null)
        {
            StopCoroutine(pathAnimationCoroutine);
            pathAnimationCoroutine = null;
        }

        // Clear visuals
        pathRenderer.positionCount = 0;
        ClearPathVisuals();

        // Clear data
        currentPath.ClearCorners();
        currentDestination = null;
    }

    public void SetUserLocation(Vector3 position)
    {
        if (userLocation)
        {
            // Make sure position is on NavMesh
            NavMeshHit hit;
            if (NavMesh.SamplePosition(position, out hit, 5f, NavMesh.AllAreas))
            {
                userLocation.position = hit.position;
            }
            else
            {
                userLocation.position = position;
            }

            lastUserPosition = userLocation.position;

            // Update path if destination exists
            if (currentDestination)
            {
                UpdateNavMeshPath();
            }
        }
    }

    public float GetRemainingDistance()
    {
        if (currentPath.corners.Length < 2) return 0f;

        // Find closest corner to user
        float minDist = float.MaxValue;
        int closestIndex = 0;

        for (int i = 0; i < currentPath.corners.Length; i++)
        {
            float dist = Vector3.Distance(userLocation.position, currentPath.corners[i]);
            if (dist < minDist)
            {
                minDist = dist;
                closestIndex = i;
            }
        }

        // Calculate remaining distance
        // Calculate remaining distance
        float remaining = 0f;
        for (int i = closestIndex; i < currentPath.corners.Length - 1; i++)
        {
            remaining += Vector3.Distance(currentPath.corners[i], currentPath.corners[i + 1]);
        }

        return remaining;
    }

    // Check if user has reached destination
    public bool HasReachedDestination()
    {
        if (!currentDestination || !userLocation) return false;

        // Get the nearest entrance
        Transform nearestEntrance = currentDestination.GetNearestEntrance(userLocation.position);

        float distanceToDestination = Vector3.Distance(
            userLocation.position,
            nearestEntrance.position
        );

        return distanceToDestination < 2f; // Within 2 units
    }

    void OnDrawGizmos()
    {
        // Draw NavMesh path corners
        if (currentPath != null && currentPath.corners.Length > 0)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < currentPath.corners.Length; i++)
            {
                Gizmos.DrawWireSphere(currentPath.corners[i], 0.3f);

                if (i > 0)
                {
                    Gizmos.DrawLine(currentPath.corners[i - 1], currentPath.corners[i]);
                }
            }
        }

        // Draw user position
        if (userLocation)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(userLocation.position, 0.5f);
        }

        // Draw destination - show the selected entrance
        if (currentDestination && Application.isPlaying)
        {
            Transform nearestEntrance = currentDestination.GetNearestEntrance(userLocation.position);
            if (nearestEntrance)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(nearestEntrance.position, 0.5f);
            }
        }
    }
}