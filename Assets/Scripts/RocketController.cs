using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.SceneManagement;

public class RocketController : MonoBehaviour
{
    [Header("References")]
    public PathManager pathManager;
    public GameObject rocketPrefab;
    public GameObject starPrefab;
    public GameObject exhaustPrefab;
    public GameObject successParticlePrefab;
    public Button resetButton;
    public TextMeshProUGUI congratsText;   

    [Header("Settings")]
    public float checkpointRadius = 0.4f;
    public float rocketFollowSpeed = 10f;
    public float returnSpeed = 6f;
    public float maxPointerDistance = 1.2f;
    public float startGrabRadius = 0.6f;

    [Header("Stars")]
    public float starSpacing = 0.3f;
    public float starSpawnDelay = 0.05f;
    public int poolSize = 50;

    [Header("SFX")]
    public AudioSource audioSource;
    public AudioClip moveSFX;
    public AudioClip checkpointSFX;
    public AudioClip finishSFX;

    private GameObject rocket;
    private GameObject exhaust;
    private int lastCheckpoint = 0;
    private bool isDragging = false;
    private bool isReturning = false;
    private bool gameFinished = false;

    private StarPool starPool;
    private List<GameObject> activeStars = new List<GameObject>();
    private Coroutine starCoroutine;

    private Camera cam;

    void Start()
    {
        cam = Camera.main;
        pathManager.RefreshCheckpoints();
        UpdateCheckpointSprites();

        starPool = new StarPool(starPrefab, poolSize, this.transform);

        SpawnRocket(0);

        if (exhaustPrefab != null)
        {
            exhaust = Instantiate(exhaustPrefab, rocket.transform);
            exhaust.transform.localPosition = Vector3.zero;
            exhaust.SetActive(false);
        }

        if (resetButton != null)
            resetButton.onClick.AddListener(ResetAll);

        if (congratsText != null)
            congratsText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (isReturning || gameFinished) return;

        if (GetPointerScreen(out Vector2 pointerScreen))
        {
            Vector3 pointerWorld = ScreenToWorld(pointerScreen);
            float distToRocket = Vector3.Distance(pointerWorld, rocket.transform.position);

            if (!isDragging && distToRocket <= startGrabRadius)
            {
                StartDragging();
            }

            if (isDragging)
            {
                if (distToRocket > maxPointerDistance)
                {
                    Fail();
                    return;
                }

                Vector3 projected = GetClosestPointOnPath(pointerWorld);
                rocket.transform.position = Vector3.MoveTowards(
                    rocket.transform.position,
                    projected,
                    rocketFollowSpeed * Time.deltaTime);

                // play movement SFX
                if (audioSource != null && moveSFX != null && !audioSource.isPlaying)
                    audioSource.PlayOneShot(moveSFX);

                CheckNextCheckpoint();
            }
        }
        else if (isDragging)
        {
            Fail();
        }
    }

    void StartDragging()
    {
        isDragging = true;
        if (exhaust != null) exhaust.SetActive(true);
    }

    void StopDragging()
    {
        isDragging = false;
        if (exhaust != null) exhaust.SetActive(false);
    }

    void CheckNextCheckpoint()
    {
        int nextIndex = Mathf.Min(lastCheckpoint + 1, pathManager.Count - 1);
        Transform nextCp = pathManager.checkpoints[nextIndex];
        if (Vector3.Distance(rocket.transform.position, nextCp.position) <= checkpointRadius)
        {
            OnCheckpointPassed(nextIndex);
        }
    }

    void OnCheckpointPassed(int index)
    {
        StopDragging();
        lastCheckpoint = index;
        UpdateCheckpointSprites();
        var cpSprite = pathManager.checkpoints[index].GetComponent<SpriteRenderer>();
        if (cpSprite != null) cpSprite.enabled = false;

        if (starCoroutine != null) StopCoroutine(starCoroutine);
        starCoroutine = StartCoroutine(SpawnStars(lastCheckpoint - 1, lastCheckpoint));

        if (successParticlePrefab != null)
        {
            var burst = Instantiate(successParticlePrefab, pathManager.checkpoints[index].position, Quaternion.identity);
            Destroy(burst, 2f);
        }
        if (audioSource != null && checkpointSFX != null)
            audioSource.PlayOneShot(checkpointSFX);

        if (lastCheckpoint >= pathManager.Count - 1)
        {
            OnGameFinish();
        }
        
    }

    void Fail()
    {
        StopDragging();
        if (starCoroutine != null) StopCoroutine(starCoroutine);
        StartCoroutine(ReturnToCheckpoint(lastCheckpoint));
    }

    IEnumerator ReturnToCheckpoint(int idx)
    {
        isReturning = true;
        Transform cp = pathManager.checkpoints[idx];
        while (Vector3.Distance(rocket.transform.position, cp.position) > 0.01f)
        {
            rocket.transform.position = Vector3.MoveTowards(
                rocket.transform.position,
                cp.position,
                returnSpeed * Time.deltaTime);
            yield return null;
        }
        rocket.transform.position = cp.position;
        isReturning = false;
    }
    private void UpdateCheckpointSprites()
{
    for (int i = 0; i < pathManager.checkpoints.Count; i++)
    {
        var sr = pathManager.checkpoints[i].GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            // Only show the NEXT checkpoint
            sr.enabled = (i == lastCheckpoint + 1);
        }
    }
}


    public void ResetAll()
    {
        StopAllCoroutines();
        isDragging = false;
        isReturning = false;
        gameFinished = false;
        lastCheckpoint = 0;

        foreach (var s in activeStars) starPool.Return(s);
        activeStars.Clear();

        if (rocket != null) Destroy(rocket);
        SpawnRocket(0);
        UpdateCheckpointSprites();
        foreach (var cp in pathManager.checkpoints)
        {
            var sr = cp.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;
        }

        if (congratsText != null)
            congratsText.gameObject.SetActive(false);
    }

    void OnGameFinish()
{
    gameFinished = true;
    StopDragging();

    if (congratsText != null)
        congratsText.gameObject.SetActive(true);

    if (audioSource != null && finishSFX != null)
        audioSource.PlayOneShot(finishSFX);
    if (SceneManager.GetActiveScene().name == "TracingB")
    {
        Debug.Log("Reached final scene. Game ends here.");
    }
    else
    {
        StartCoroutine(LoadNextSceneAfterDelay(2f));
    }
}

    IEnumerator LoadNextSceneAfterDelay(float delay)
{
    yield return new WaitForSeconds(delay);
    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
}

    IEnumerator SpawnStars(int from, int to)
    {
        if (from < 0 || to <= from) yield break;

        Vector3 a = pathManager.checkpoints[from].position;
        Vector3 b = pathManager.checkpoints[to].position;
        float length = Vector3.Distance(a, b);
        int steps = Mathf.Max(1, Mathf.FloorToInt(length / starSpacing));

        for (int i = 0; i <= steps; i++)
        {
            Vector3 pos = Vector3.Lerp(a, b, (float)i / steps);
            var star = starPool.Get(pos);
            activeStars.Add(star);
            yield return new WaitForSeconds(starSpawnDelay);
        }
    }

    void SpawnRocket(int index)
    {
        rocket = Instantiate(rocketPrefab, pathManager.checkpoints[index].position, Quaternion.identity);
        var sr = rocket.GetComponent<SpriteRenderer>();
        if (sr != null) { sr.sortingLayerName = "rocket"; sr.sortingOrder = 4; }
    }

    Vector3 GetClosestPointOnPath(Vector3 point)
    {
        Vector3 best = point;
        float bestDist = float.MaxValue;
        for (int i = 0; i < pathManager.Count - 1; i++)
        {
            Vector3 a = pathManager.checkpoints[i].position;
            Vector3 b = pathManager.checkpoints[i + 1].position;
            Vector3 proj = ClosestPointOnSegment(a, b, point);
            float d = (proj - point).sqrMagnitude;
            if (d < bestDist) { best = proj; bestDist = d; }
        }
        return best;
    }

    Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        float t = Vector3.Dot(p - a, ab) / Vector3.Dot(ab, ab);
        t = Mathf.Clamp01(t);
        return a + ab * t;
    }

    Vector3 ScreenToWorld(Vector2 screen)
    {
        Vector3 wp = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        wp.z = 0;
        return wp;
    }

    bool GetPointerScreen(out Vector2 pos)
    {
        if (Input.touchCount > 0)
        {
            pos = Input.GetTouch(0).position;
            return Input.GetTouch(0).phase != TouchPhase.Ended;
        }
        pos = Input.mousePosition;
        return Input.GetMouseButton(0);
    }
}
