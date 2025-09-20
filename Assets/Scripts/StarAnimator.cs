using UnityEngine;
using System.Collections;

[RequireComponent(typeof(SpriteRenderer))]
public class StarAnimator : MonoBehaviour
{
    public float popScale = 1.2f;
    public float popDuration = 0.2f;
    public float fadeDuration = 0.4f;

    private SpriteRenderer sr;
    private Vector3 baseScale;
    private Color baseColor;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        baseColor = sr.color;
    }

    void OnEnable()
    {
        transform.localScale = Vector3.zero;
        sr.color = baseColor;
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        float t = 0f;
        while (t < popDuration)
        {
            t += Time.deltaTime;
            float p = t / popDuration;
            transform.localScale = Vector3.Lerp(Vector3.zero, baseScale * popScale, p);
            yield return null;
        }

        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(1f, 0f, t / fadeDuration);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
            yield return null;
        }

        gameObject.SetActive(false); 
    }
}
