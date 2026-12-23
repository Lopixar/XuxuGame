using System.Collections.Generic;
using UnityEngine;

// Plays the frames in Resources/Characters/<character>:
// idle_00..  attack_00..  walk_00..
public class CharacterAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private string character;
    [SerializeField] private float framesPerSecond = 10f;

    public string Character => character;

    private Sprite[] idle;
    private Sprite[] attack;
    private Sprite[] walk;

    // Halves kept after each cut (true = top half).
    private readonly List<bool> cuts = new List<bool>();
    private Vector3 lastPosition;
    private float clock;
    private float attackTime;
    private float attackDuration;

    private void Awake()
    {
        idle = Load("idle");
        attack = Load("attack");
        walk = Load("walk");
        lastPosition = transform.position;
        Show(idle);
    }

    private Sprite[] Load(string clip)
    {
        List<Sprite> frames = new List<Sprite>();
        Sprite frame;
        while ((frame = Resources.Load<Sprite>("Characters/" + character + "/" + clip + "_" + frames.Count.ToString("00"))) != null)
        {
            frames.Add(frame);
        }
        return frames.ToArray();
    }

    // The tower drawings look to the left.
    public void Face(Vector3 target)
    {
        if (attack.Length > 0)
        {
            body.flipX = target.x > transform.position.x;
        }
    }

    public void Attack(Vector3 target, float maxSeconds)
    {
        if (attack.Length == 0)
        {
            return;
        }

        Face(target);
        attackTime = 0f;
        attackDuration = Mathf.Min(attack.Length / framesPerSecond, maxSeconds);
    }

    // Enemy.CutInHalf: from now on every frame shows only that half.
    public void Cut(bool keepTop)
    {
        cuts.Add(keepTop);
        body.sprite = Battlefield.Half(body.sprite, keepTop);
    }

    private void LateUpdate()
    {
        if (Time.deltaTime == 0f)
        {
            return;
        }

        clock += Time.deltaTime;
        bool moved = (transform.position - lastPosition).sqrMagnitude > 0.000001f;
        lastPosition = transform.position;

        if (attackTime < attackDuration)
        {
            Show(attack, (int)(attackTime / attackDuration * attack.Length));
            attackTime += Time.deltaTime;
            return;
        }

        Sprite[] clip = moved && walk.Length > 0 ? walk : idle;
        Show(clip, (int)(clock * framesPerSecond));
    }

    private void Show(Sprite[] clip, int index = 0)
    {
        if (body == null || clip.Length == 0)
        {
            return;
        }

        Sprite sprite = clip[index % clip.Length];
        foreach (bool keepTop in cuts)
        {
            sprite = Battlefield.Half(sprite, keepTop);
        }
        body.sprite = sprite;
    }
}
