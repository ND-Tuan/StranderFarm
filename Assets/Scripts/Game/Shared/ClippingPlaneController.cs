using UnityEngine;

public class ClipPlaneController : MonoBehaviour
{
    [Header("Plane dùng để cắt")]
    public Transform clippingPlane;

    [Header("Renderer/object bị cắt")]
    public Renderer[] targetRenderers;

    [Header("Đảo chiều cắt")]
    public bool invert;

    [Header("Ngưỡng tô màu mặt trong")]
    [Range(-1f, 1f)]
    public float insideColorThreshold = 0f;

    private void Update()
    {
        if (clippingPlane == null) return;

        foreach (Renderer rend in targetRenderers)
        {
            if (rend == null) continue;

            Material mat = rend.material;

            Vector3 objectOrigin = rend.transform.position;

            Vector3 worldNormal = clippingPlane.up;

            if (invert)
            {
                worldNormal = -worldNormal;
            }

            Vector3 localNormal = rend.transform.InverseTransformDirection(worldNormal).normalized;

            Vector3 localPlanePoint = rend.transform.InverseTransformPoint(clippingPlane.position);

            float a = localNormal.x;
            float b = localNormal.y;
            float c = localNormal.z;

            float d = -Vector3.Dot(localNormal, localPlanePoint);

            mat.SetFloat("_a", a);
            mat.SetFloat("_b", b);
            mat.SetFloat("_c", c);
            mat.SetFloat("_d", d);
            mat.SetFloat("_e", insideColorThreshold);
        }
    }
}