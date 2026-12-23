using UnityEngine;

// Short visual effect: gets thinner (or smaller), fades away and destroys itself.
public class FadeOut : MonoBehaviour
{
    private float duration;
    private float age;
    private bool onlyThickness;
    private Vector3 startScale;
    private SpriteRenderer body;

    public void Begin(float seconds, bool thinOnly)
    {
        duration = seconds;
        onlyThickness = thinOnly;
        startScale = transform.localScale;
        body = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= duration)
        {
            Destroy(gameObject);
            return;
        }

        float left = 1f - age / duration;
        float size = 0.4f + 0.6f * left;
        transform.localScale = new Vector3(onlyThickness ? startScale.x : startScale.x * size, startScale.y * size, 1f);
        Color color = body.color;
        color.a = Mathf.Sqrt(left);
        body.color = color;
    }
}
