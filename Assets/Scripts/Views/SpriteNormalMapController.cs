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
        _propertyBlock = new MaterialPropertyBlock();
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        ApplyNormalMap();
    }

    void OnValidate()
    {
        // Вызывается при изменении значений в инспекторе
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponent<SpriteRenderer>();
        
        ApplyNormalMap();
    }

    void OnEnable()
    {
        // Вызывается при включении объекта или компонента
        ApplyNormalMap();
    }

    void Update()
    {
#if UNITY_EDITOR
        // В редакторе периодически обновляем (на случай изменений вне этого компонента)
        if (!Application.isPlaying)
        {
            ApplyNormalMap();
        }
#endif
    }

    public void ApplyNormalMap()
    {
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
        if (_spriteRenderer != null)
        {
            _spriteRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.Clear();
            _spriteRenderer.SetPropertyBlock(_propertyBlock);
        }
    }

    void OnDisable()
    {
        // Очищаем PropertyBlock при выключении компонента
        ClearPropertyBlock();
    }

    void OnDestroy()
    {
        // Очищаем PropertyBlock при уничтожении компонента
        ClearPropertyBlock();
    }
}