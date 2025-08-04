using UnityEngine;

public class OptimizedFPSTargeter : MonoBehaviour
{
    [SerializeField] private float maxTargetDistance = 100f;
    [SerializeField] private float targetCheckInterval = 0.02f;
    [SerializeField] private LayerMask targetLayers = -1;
    [SerializeField] private string targetTag = "Target";
    [SerializeField] private float targetLossDelay = 0.1f;
    [SerializeField] private bool useNonAllocRaycast = true;

    private Camera playerCamera;
    private GameObject currentTarget;
    private GameObject lastFrameTarget;
    private RaycastHit currentHit;
    private float lastTargetCheck;
    private float targetLostTime;
    private readonly RaycastHit[] raycastBuffer = new RaycastHit[1];
    private Ray targetRay;

    public System.Action<GameObject> OnTargetAcquired;
    public System.Action OnTargetLost;
    public System.Action<RaycastHit> OnTargetHit;

    public GameObject CurrentTarget => currentTarget;
    public bool HasTarget => currentTarget != null;
    public RaycastHit CurrentHit => currentHit;
    public float DistanceToTarget => HasTarget ? currentHit.distance : float.MaxValue;
    public Vector3 TargetPoint => HasTarget ? currentHit.point : Vector3.zero;

    void Awake()
    {
        playerCamera = Camera.main;
        if (playerCamera == null)
        {
            playerCamera = GetComponent<Camera>();
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
        }

        if (playerCamera == null)
        {
            enabled = false;
        }
    }

    void Update()
    {
        if (Time.time - lastTargetCheck >= targetCheckInterval)
        {
            PerformTargetCheck();
            lastTargetCheck = Time.time;
        }

        HandleTargetEvents();
    }

    private void PerformTargetCheck()
    {
        lastFrameTarget = currentTarget;
        currentTarget = null;

        targetRay = playerCamera.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f));

        bool hitSomething = false;

        if (useNonAllocRaycast)
        {
            int hitCount = Physics.RaycastNonAlloc(targetRay, raycastBuffer, maxTargetDistance, targetLayers);
            if (hitCount > 0)
            {
                currentHit = raycastBuffer[0];
                hitSomething = true;
            }
        }
        else
        {
            if (Physics.Raycast(targetRay, out currentHit, maxTargetDistance, targetLayers))
            {
                hitSomething = true;
            }
        }

        if (hitSomething)
        {
            GameObject hitObject = currentHit.collider.gameObject;

            if (IsValidTarget(hitObject))
            {
                currentTarget = hitObject;
                targetLostTime = 0f;
            }
        }

        if (currentTarget == null && lastFrameTarget != null)
        {
            if (targetLostTime == 0f)
            {
                targetLostTime = Time.time;
            }
            else if (Time.time - targetLostTime >= targetLossDelay)
            {
                targetLostTime = 0f;
            }
            else
            {
                currentTarget = lastFrameTarget;
            }
        }
    }

    private bool IsValidTarget(GameObject obj)
    {
        if (!string.IsNullOrEmpty(targetTag))
        {
            return obj.CompareTag(targetTag);
        }

        return true;
    }

    private void HandleTargetEvents()
    {
        if (currentTarget != null && lastFrameTarget != currentTarget)
        {
            OnTargetAcquired?.Invoke(currentTarget);
            OnTargetHit?.Invoke(currentHit);
        }

        if (currentTarget == null && lastFrameTarget != null)
        {
            OnTargetLost?.Invoke();
        }
    }

    public bool IsTargeting(GameObject obj)
    {
        return currentTarget == obj;
    }

    public float GetTargetDistance()
    {
        return HasTarget ? currentHit.distance : float.MaxValue;
    }

    public Vector3 GetTargetDirection()
    {
        return HasTarget ? (currentTarget.transform.position - transform.position).normalized : Vector3.forward;
    }

    public bool IsTargetInSight()
    {
        if (!HasTarget) return false;

        Vector3 directionToTarget = (currentTarget.transform.position - playerCamera.transform.position).normalized;
        float dotProduct = Vector3.Dot(playerCamera.transform.forward, directionToTarget);

        return dotProduct > 0.1f;
    }
}