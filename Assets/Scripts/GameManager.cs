using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central coordinator that spawns bullets, tracks score, and manages game over state.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] private GameObject corePrefab;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform runtimeRoot;

    [Header("Gameplay Settings")]
    [SerializeField] private float spawnRadius = 0f;
    [SerializeField] private float spawnRadiusPadding = 1f;
    [SerializeField] private float initialSpawnInterval = 2f;
    [SerializeField] private float minimumSpawnInterval = 0.25f;
    [SerializeField] private float spawnAcceleration = 0.05f;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI bestScoreText;
    [SerializeField] private TextMeshProUGUI finalScoreText;
    [SerializeField] private TextMeshProUGUI gameOverBestScoreText;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Effects")]
    [SerializeField] private GameObject fireworksPrefab;

    private float survivalTime;
    private float spawnTimer;
    private float bestScore;
    private bool isGameOver;
    private float resolvedSpawnRadius;
    private Transform coreTransform;
    private GameObject bulletTemplate;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        bestScore = PlayerPrefs.GetFloat("BestScore", 0f);
        StartGame();
    }

    private void Update()
    {
        if (isGameOver)
        {
            return;
        }

        survivalTime += Time.deltaTime;
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnBullet();
            float dynamicInterval = Mathf.Max(minimumSpawnInterval, initialSpawnInterval - survivalTime * spawnAcceleration);
            spawnTimer = dynamicInterval;
        }

        UpdateScoreText();
    }

    public void GameOver()
    {
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        Time.timeScale = 0f;

        if (survivalTime > bestScore)
        {
            bestScore = survivalTime;
            PlayerPrefs.SetFloat("BestScore", bestScore);

            if (fireworksPrefab != null)
            {
                Instantiate(fireworksPrefab, Vector3.zero, Quaternion.identity, runtimeRoot);
            }
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        UpdateBestScoreText();
        UpdateFinalScoreText();
    }

    public void RestartGame()
    {
        Debug.Log("[GameManager] RestartGame invoked");
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }

    private void StartGame()
    {
        Time.timeScale = 1f;
        isGameOver = false;
        survivalTime = 0f;
        spawnTimer = initialSpawnInterval;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        bulletTemplate = PrepareTemplateInstance(bulletPrefab);
        ClearSceneBullets();

        SpawnCoreIfNeeded();
        SpawnPlayerIfNeeded();
        ResolveSpawnRadius();
        EnsureHudTextElements();
        EnsureGameOverBestScoreText();
        UpdateScoreText();
        UpdateBestScoreText();
    }

    private void ResolveSpawnRadius()
    {
        if (spawnRadius > 0f)
        {
            resolvedSpawnRadius = spawnRadius;
            return;
        }

        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            float boundary = Mathf.Max(halfHeight, halfWidth);
            resolvedSpawnRadius = boundary + Mathf.Max(0f, spawnRadiusPadding);
        }
        else
        {
            resolvedSpawnRadius = 8f;
        }
    }

    private void SpawnCoreIfNeeded()
    {
        GameObject coreObj = GameObject.FindGameObjectWithTag("Core");
        if (coreObj == null && corePrefab != null)
        {
            coreObj = Instantiate(corePrefab, Vector3.zero, Quaternion.identity, runtimeRoot);
        }

        if (coreObj != null)
        {
            coreTransform = coreObj.transform;
        }
    }

    private void SpawnPlayerIfNeeded()
    {
        if (GameObject.FindGameObjectWithTag("Player") == null && playerPrefab != null)
        {
            Vector3 spawnPos = Vector3.right * (2f / 3f);
            Instantiate(playerPrefab, spawnPos, Quaternion.identity, runtimeRoot);
        }
    }

    private void SpawnBullet()
    {
        if (bulletPrefab == null)
        {
            return;
        }

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float radius = resolvedSpawnRadius > 0f ? resolvedSpawnRadius : spawnRadius;
        Vector3 position = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
        GameObject bulletObj = Instantiate(bulletPrefab, position, Quaternion.identity, runtimeRoot);
        if (!bulletObj.activeSelf)
        {
            bulletObj.SetActive(true);
        }
        Bullet bullet = bulletObj.GetComponent<Bullet>();
        if (bullet != null)
        {
            Vector3 target = coreTransform != null ? coreTransform.position : Vector3.zero;
            bullet.SetTarget(target);
        }
    }

    private GameObject PrepareTemplateInstance(GameObject template)
    {
        if (template != null && template.scene.IsValid())
        {
            template.SetActive(false);
            template.transform.position = new Vector3(1000f, 1000f, template.transform.position.z);
            return template;
        }

        return null;
    }

    private void ClearSceneBullets()
    {
        GameObject[] existingBullets = GameObject.FindGameObjectsWithTag("Bullet");
        foreach (GameObject bullet in existingBullets)
        {
            if (bullet == bulletTemplate)
            {
                continue;
            }

            Destroy(bullet);
        }
    }

    private void EnsureHudTextElements()
    {
        if (scoreText == null)
        {
            scoreText = CreateHudText("InGameScoreText", new Vector2(24f, -24f), "Time: 0.00");
        }

        if (bestScoreText == null)
        {
            bestScoreText = CreateHudText("InGameBestScoreText", new Vector2(24f, -72f), "Best: 0.00");
        }
    }

    private void EnsureGameOverBestScoreText()
    {
        if (gameOverBestScoreText != null || gameOverPanel == null)
        {
            return;
        }

        Transform candidate = gameOverPanel.transform.Find("GameOverBestScoreText");
        if (candidate != null)
        {
            gameOverBestScoreText = candidate.GetComponent<TextMeshProUGUI>();
        }
    }

    private TextMeshProUGUI CreateHudText(string name, Vector2 anchoredPosition, string defaultText)
    {
        RectTransform parentRect = GetCanvasRoot();
        if (parentRect == null)
        {
            Debug.LogWarning($"[GameManager] Cannot create '{name}' because no Canvas root was found.");
            return null;
        }

        GameObject textObj = new GameObject(name);
        textObj.layer = parentRect.gameObject.layer;
        RectTransform rect = textObj.AddComponent<RectTransform>();
        rect.SetParent(parentRect, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(280f, 44f);

        CanvasRenderer renderer = textObj.AddComponent<CanvasRenderer>();
        renderer.cullTransparentMesh = true;

        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.text = defaultText;
        text.fontSize = 36f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;

        return text;
    }

    private RectTransform GetCanvasRoot()
    {
        if (gameOverPanel != null)
        {
            Transform parent = gameOverPanel.transform.parent;
            return parent as RectTransform;
        }

        Canvas canvas = FindObjectOfType<Canvas>();
        return canvas != null ? canvas.GetComponent<RectTransform>() : null;
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Time: {survivalTime:F2}";
        }
    }

    private void UpdateBestScoreText()
    {
        if (bestScoreText != null)
        {
            bestScoreText.text = $"Best: {bestScore:F2}";
        }

        if (gameOverBestScoreText != null)
        {
            gameOverBestScoreText.text = $"Best: {bestScore:F2}";
        }
    }

    private void UpdateFinalScoreText()
    {
        if (finalScoreText != null)
        {
            finalScoreText.text = $"Time: {survivalTime:F2}";
        }
    }
}
