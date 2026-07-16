using UnityEngine;

/// <summary>Reusable cylindrical range visualization for building placement previews.</summary>
public sealed class OperationalRangePreview : MonoBehaviour
{
    [SerializeField] private bool _showInPreview = true;
    [SerializeField, Min(0.05f)] private float _wallHeight = 2f;
    [SerializeField, Min(0.001f)] private float _edgeWidth = 0.12f;
    [SerializeField] private Color _color = new Color(0.05f, 0.95f, 1f, 0.95f);
    [SerializeField] private Material _material;

    private GameObject _root;
    private MeshRenderer _wallRenderer;
    private LineRenderer _bottomEdge;
    private LineRenderer _topEdge;
    private Mesh _wallMesh;
    private MaterialPropertyBlock _propertyBlock;
    private float _radius;
    private float _builtRadius = -1f;
    private float _builtHeight = -1f;
    private bool _isPlacementPreview;

    private const int Segments = 96;
    private const float HeightOffset = 0.05f;
    private const string DefaultMaterialPath = "Materials/PreviewRangeLightWall";

    public void SetRange(float radius)
    {
        _radius = Mathf.Max(0f, radius);
    }

    public void SetPlacementPreview(bool isPreview)
    {
        _isPlacementPreview = isPreview;
    }

    private void LateUpdate()
    {
        bool visible = _showInPreview && _isPlacementPreview;
        SetActive(visible);
        if (!visible) return;

        EnsureRenderers();
        RebuildGeometryIfNeeded();
        UpdateColors();
    }

    private void OnDisable()
    {
        SetActive(false);
    }

    private void OnDestroy()
    {
        if (_wallMesh != null) Destroy(_wallMesh);
    }

    private void EnsureRenderers()
    {
        if (_root != null) return;

        _root = new GameObject("Operational Range Preview");
        _root.transform.SetParent(transform, false);
        MeshFilter filter = _root.AddComponent<MeshFilter>();
        _wallRenderer = _root.AddComponent<MeshRenderer>();
        _wallRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _wallRenderer.receiveShadows = false;
        _wallRenderer.sharedMaterial = GetMaterial();

        _wallMesh = new Mesh { name = "Operational Range Wall Mesh" };
        filter.sharedMesh = _wallMesh;
        _bottomEdge = CreateEdge("Bottom Edge");
        _topEdge = CreateEdge("Top Edge");
        _propertyBlock = new MaterialPropertyBlock();
    }

    private LineRenderer CreateEdge(string edgeName)
    {
        GameObject edgeObject = new GameObject(edgeName);
        edgeObject.transform.SetParent(_root.transform, false);
        LineRenderer edge = edgeObject.AddComponent<LineRenderer>();
        edge.useWorldSpace = false;
        edge.loop = true;
        edge.positionCount = Segments;
        edge.numCapVertices = 4;
        edge.numCornerVertices = 4;
        edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        edge.receiveShadows = false;
        edge.sharedMaterial = GetMaterial();
        return edge;
    }

    private void RebuildGeometryIfNeeded()
    {
        float height = Mathf.Max(0.05f, _wallHeight);
        if (Mathf.Abs(_builtRadius - _radius) <= 0.001f && Mathf.Abs(_builtHeight - height) <= 0.001f) return;

        Vector3[] vertices = new Vector3[(Segments + 1) * 2];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[Segments * 12];
        for (int i = 0; i <= Segments; i++)
        {
            float progress = i / (float)Segments;
            float radians = progress * Mathf.PI * 2f;
            int vertex = i * 2;
            vertices[vertex] = Point(_radius, HeightOffset, radians);
            vertices[vertex + 1] = Point(_radius, HeightOffset + height, radians);
            uvs[vertex] = new Vector2(progress, 0f);
            uvs[vertex + 1] = new Vector2(progress, 1f);
        }
        for (int i = 0; i < Segments; i++)
        {
            int v = i * 2;
            int t = i * 12;
            triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
            triangles[t + 3] = v + 1; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            triangles[t + 6] = v + 2; triangles[t + 7] = v + 1; triangles[t + 8] = v;
            triangles[t + 9] = v + 2; triangles[t + 10] = v + 3; triangles[t + 11] = v + 1;
        }
        _wallMesh.Clear();
        _wallMesh.vertices = vertices;
        _wallMesh.uv = uvs;
        _wallMesh.triangles = triangles;
        _wallMesh.RecalculateBounds();
        UpdateEdge(_bottomEdge, HeightOffset);
        UpdateEdge(_topEdge, HeightOffset + height);
        _builtRadius = _radius;
        _builtHeight = height;
    }

    private void UpdateEdge(LineRenderer edge, float height)
    {
        edge.startWidth = edge.endWidth = Mathf.Max(0.001f, _edgeWidth);
        for (int i = 0; i < Segments; i++)
        {
            edge.SetPosition(i, Point(_radius, height, i / (float)Segments * Mathf.PI * 2f));
        }
    }

    private void UpdateColors()
    {
        float pulse = 0.72f + Mathf.Sin(Time.time * 3f) * 0.28f;
        Color edgeColor = WithAlpha(_color, _color.a * Mathf.Lerp(0.75f, 1f, pulse));
        Color wallColor = WithAlpha(_color, _color.a * Mathf.Lerp(0.18f, 0.34f, pulse));
        _bottomEdge.startColor = _bottomEdge.endColor = edgeColor;
        _topEdge.startColor = _topEdge.endColor = edgeColor;
        _propertyBlock.Clear();
        _propertyBlock.SetColor("_Color", wallColor);
        _propertyBlock.SetColor("_TintColor", wallColor);
        _wallRenderer.SetPropertyBlock(_propertyBlock);
    }

    private static Vector3 Point(float radius, float height, float radians)
    {
        return new Vector3(Mathf.Cos(radians) * radius, height, Mathf.Sin(radians) * radius);
    }

    private Material GetMaterial()
    {
        return _material != null ? _material : Resources.Load<Material>(DefaultMaterialPath);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    private void SetActive(bool active)
    {
        if (_root != null) _root.SetActive(active);
    }
}
