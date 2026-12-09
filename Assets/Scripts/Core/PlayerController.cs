using System.Collections;
using UnityEngine;

/// <summary>格子步进移动。角色永远站在整数格上，不用碰撞体。</summary>
public class PlayerController : MonoBehaviour
{
    public GameManager gm;
    public Vector2Int cell;
    public Vector2Int facing = Vector2Int.down;
    public float stepTime = 0.12f;

    bool moving;
    SpriteRenderer sr;
    Sprite sDown, sUp, sSide;

    public void Init(GameManager manager, Vector2Int start)
    {
        gm = manager;
        sDown = Art.Get("actor_player_down", SpriteFactory.ActorDown);
        sUp = Art.Get("actor_player_up", SpriteFactory.ActorUp);
        sSide = Art.Get("actor_player_side", SpriteFactory.ActorSide);

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 100;

        cell = start;
        transform.position = gm.CellToWorld(start);
        UpdateSprite();
    }

    public void SetCell(Vector2Int c)
    {
        StopAllCoroutines();
        moving = false;
        cell = c;
        transform.position = gm.CellToWorld(c);
        UpdateSprite();
    }

    void Update()
    {
        if (moving || gm == null || gm.Busy) return;

        Vector2Int dir = Vector2Int.zero;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) dir = Vector2Int.up;
        else if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) dir = Vector2Int.down;
        else if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) dir = Vector2Int.left;
        else if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) dir = Vector2Int.right;

        if (dir == Vector2Int.zero) return;

        facing = dir;
        UpdateSprite();

        if (gm.IsSolid(cell + dir)) return;
        StartCoroutine(Step(dir));
    }

    IEnumerator Step(Vector2Int dir)
    {
        moving = true;

        Vector3 from = gm.CellToWorld(cell);
        Vector3 to = gm.CellToWorld(cell + dir);
        float t = 0f;

        while (t < stepTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / stepTime);
            transform.position = Vector3.Lerp(from, to, k) + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.04f, 0f);
            yield return null;
        }

        transform.position = to;
        cell += dir;
        sr.sortingOrder = gm.SortOrder(cell) + 2;
        moving = false;
        Audio.Sfx("sfx_step", 0.45f + Random.Range(0f, 0.15f));

        gm.OnPlayerArrive(cell);
    }

    void UpdateSprite()
    {
        if (sr == null) return;

        if (facing == Vector2Int.up) { sr.sprite = sUp; sr.flipX = false; }
        else if (facing == Vector2Int.down) { sr.sprite = sDown; sr.flipX = false; }
        else { sr.sprite = sSide; sr.flipX = facing == Vector2Int.left; }

        sr.sortingOrder = gm.SortOrder(cell) + 2;
    }
}
