using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class EnemyHighlighter : MonoBehaviour
{
    public PlayerStateController playerState; // arrastra el Player aquí
    public Material normalMaterial;
    public Material berserkMaterial;

    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        if (playerState != null)
            playerState.OnBerserkChanged += HandleBerserkChanged;
    }

    void OnDisable()
    {
        if (playerState != null)
            playerState.OnBerserkChanged -= HandleBerserkChanged;
    }

    private void HandleBerserkChanged(bool isActive)
    {
        sr.material = isActive ? berserkMaterial : normalMaterial;
    }
}
