using UnityEngine;

/// <summary>
/// Controls the shield that orbits around the core and reverses direction on tap/click.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Orbit Settings")]
    [SerializeField] private Transform orbitCenter;
    [SerializeField] private float orbitRadius = 2f;
    [SerializeField] private float angularSpeed = 180f; // degrees per second
    [SerializeField] private bool alignShieldOutward = true;

    private float currentAngle; // stored in radians
    private int orbitDirection = 1; // 1 = CCW, -1 = CW

    private void Awake()
    {
        // Auto-wire the core if not assigned.
        if (orbitCenter == null)
        {
            GameObject coreObj = GameObject.FindGameObjectWithTag("Core");
            if (coreObj != null)
            {
                orbitCenter = coreObj.transform;
            }
        }
    }

    private void Start()
    {
        Vector3 centerPos = GetCenterPosition();
        Vector3 offset = transform.position - centerPos;

        if (offset.sqrMagnitude <= Mathf.Epsilon)
        {
            offset = Vector3.right * orbitRadius;
        }
        else
        {
            orbitRadius = offset.magnitude;
        }

        currentAngle = Mathf.Atan2(offset.y, offset.x);
        UpdateShieldPosition();
    }

    private void Update()
    {
        HandleInput();

        float angularSpeedRad = Mathf.Deg2Rad * Mathf.Max(angularSpeed, 0f);
        currentAngle += orbitDirection * angularSpeedRad * Time.deltaTime;
        UpdateShieldPosition();
    }

    private void HandleInput()
    {
        bool reverse = Input.GetMouseButtonDown(0);

        if (!reverse && Input.touchCount > 0)
        {
            foreach (Touch touch in Input.touches)
            {
                if (touch.phase == TouchPhase.Began)
                {
                    reverse = true;
                    break;
                }
            }
        }

        if (reverse)
        {
            orbitDirection *= -1;
        }
    }

    private void UpdateShieldPosition()
    {
        Vector3 centerPos = GetCenterPosition();
        Vector3 offset = new Vector3(Mathf.Cos(currentAngle), Mathf.Sin(currentAngle), 0f) * orbitRadius;
        Vector3 newPosition = centerPos + offset;

        transform.position = new Vector3(newPosition.x, newPosition.y, transform.position.z);

        if (alignShieldOutward && offset.sqrMagnitude > 0.0001f)
        {
            transform.up = offset.normalized;
        }
    }

    private Vector3 GetCenterPosition()
    {
        return orbitCenter != null ? orbitCenter.position : Vector3.zero;
    }
}
