using UnityEngine;

public class CheckIfBehindPlayer : MonoBehaviour
{
    private GameObject brenus;
    private SpriteRenderer spriteRenderer;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        brenus = GameObject.FindGameObjectWithTag("Player");
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        spriteRenderer.sortingOrder = transform.position.y > brenus.transform.position.y ? -12 : 16;
    }
}
