using UnityEngine;

public class CratePullHint : MonoBehaviour
{
    [SerializeField] private Collider2D crateCollider;
    [SerializeField] private GameObject hint;
    [SerializeField] private float touchGap = 0.15f;
    [SerializeField] private float blockCheckWidth = 0.1f;
    [SerializeField] private float heightAbove = 0.45f;
    [SerializeField] private float bobAmount = 0.06f;
    [SerializeField] private float bobSpeed = 4f;

    private readonly Collider2D[] hits = new Collider2D[8];
    private ContactFilter2D filter;

    private void Awake()
    {
        filter = new ContactFilter2D { useTriggers = false };
        if (crateCollider == null)
            crateCollider = GetComponent<Collider2D>();
        if (hint != null)
            hint.SetActive(false);
    }

    private void LateUpdate()
    {
        if (hint == null || crateCollider == null)
            return;
        bool show = ShouldShow();
        if (hint.activeSelf != show)
            hint.SetActive(show);
        if (show)
        {
            Bounds c = crateCollider.bounds;
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
            hint.transform.position = new Vector3(c.center.x, c.max.y + heightAbove + bob, hint.transform.position.z);
        }
    }

    private bool ShouldShow()
    {
        PlayerController player = PlayerController.Local;
        if (player == null || !player.IsGrounded)
            return false;
        Collider2D playerCollider = player.GetComponent<Collider2D>();
        if (playerCollider == null)
            return false;

        Bounds c = crateCollider.bounds;
        Bounds p = playerCollider.bounds;
        if (p.min.y > c.center.y || p.max.y < c.min.y + 0.1f)
            return false;

        float side;
        if (p.max.x <= c.min.x + 0.05f && c.min.x - p.max.x <= touchGap)
            side = 1f;
        else if (p.min.x >= c.max.x - 0.05f && p.min.x - c.max.x <= touchGap)
            side = -1f;
        else
            return false;

        float farEdge = side > 0f ? c.max.x : c.min.x;
        Vector2 center = new Vector2(farEdge + side * (blockCheckWidth * 0.5f + 0.02f), c.center.y);
        Vector2 size = new Vector2(blockCheckWidth, c.size.y * 0.6f);
        int count = Physics2D.OverlapBox(center, size, 0f, filter, hits);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = hits[i];
            if (other == crateCollider || other == playerCollider)
                continue;
            if (other.GetComponentInParent<PlayerController>() != null)
                continue;
            return true;
        }
        return false;
    }
}
