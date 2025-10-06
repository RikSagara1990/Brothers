using UnityEngine;

[ExecuteInEditMode]
public class SpriteNormalMapController : MonoBehaviour
{
    [SerializeField] private Texture2D _normalMap;
    [SerializeField] private SpriteRenderer _spriteRenderer;

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
    private MaterialPropertyBlock _propertyBlock;

    void Awake()
    {
        EnsurePropertyBlockInitialized();
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        ApplyNormalMap();
    }

    void OnValidate()
    {
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponent<SpriteRenderer>();

        ApplyNormalMap();
    }

    void OnEnable()
    {
        ApplyNormalMap();
    }

    void Update()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            ApplyNormalMap();
        }
#endif
    }

    public void ApplyNormalMap()
    {
        EnsurePropertyBlockInitialized();

        if (_spriteRenderer == null || _normalMap == null)
        {
            ClearPropertyBlock();
            return;
        }

        _spriteRenderer.GetPropertyBlock(_propertyBlock);
        _propertyBlock.SetTexture(BumpMap, _normalMap);
        _spriteRenderer.SetPropertyBlock(_propertyBlock);
    }

    public void SetNormalMap(Texture2D normalMap)
    {
        _normalMap = normalMap;
        ApplyNormalMap();
    }

    private void ClearPropertyBlock()
    {
        EnsurePropertyBlockInitialized();

        if (_spriteRenderer != null)
        {
            _spriteRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.Clear();
            _spriteRenderer.SetPropertyBlock(_propertyBlock);
        }
    }

    private void EnsurePropertyBlockInitialized()
    {
        if (_propertyBlock == null)
        {
            _propertyBlock = new MaterialPropertyBlock();
        }
    }

    void OnDisable()
    {
        ClearPropertyBlock();
    }

    void OnDestroy()
    {
        ClearPropertyBlock();
    }
}