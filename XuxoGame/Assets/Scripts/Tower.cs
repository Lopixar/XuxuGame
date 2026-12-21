using UnityEngine;

public class Tower : MonoBehaviour
{
    [SerializeField] private string displayName = "Tower";
    [SerializeField] private int cost = 50;
    [SerializeField] private float range = 2f;
    [SerializeField] [Range(1, 2)] private int size = 1;
    [SerializeField] private SpriteRenderer rangeIndicator;

    private bool isPlaced;

    private void Awake()
    {
        CheckInspectorValues();
        UpdateRangeIndicatorSize();
    }

    public string GetDisplayName()
    {
        return displayName;
    }

    public int GetCost()
    {
        return cost;
    }

    public float GetRange()
    {
        return range;
    }

    public int GetSize()
    {
        return size;
    }

    public bool IsPlaced()
    {
        return isPlaced;
    }

    public void MarkAsPlaced()
    {
        isPlaced = true;
        SetRangeVisible(false);
    }

    public void SetRangeVisible(bool visible)
    {
        if (rangeIndicator == null)
        {
            return;
        }

        rangeIndicator.enabled = visible;
    }

    public void SetRangeColor(Color color)
    {
        if (rangeIndicator == null)
        {
            return;
        }

        rangeIndicator.color = color;
    }

    private void UpdateRangeIndicatorSize()
    {
        if (rangeIndicator == null || rangeIndicator.sprite == null)
        {
            return;
        }

        float spriteDiameter = rangeIndicator.sprite.bounds.size.x;
        float scale = range * 2f / spriteDiameter;
        rangeIndicator.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void CheckInspectorValues()
    {
        if (cost < 0)
        {
            Debug.LogError(name + ": Cost cannot be negative in the Inspector.");
        }

        if (range <= 0f)
        {
            Debug.LogError(name + ": Range must be greater than 0 in the Inspector.");
        }

        if (rangeIndicator == null)
        {
            Debug.LogError(name + ": drag the RangeIndicator child into the Range Indicator field in the Inspector.");
        }
        else if (rangeIndicator.sprite == null)
        {
            Debug.LogError(name + ": the RangeIndicator has no sprite. Set it to the Circle sprite.");
        }
    }
}
