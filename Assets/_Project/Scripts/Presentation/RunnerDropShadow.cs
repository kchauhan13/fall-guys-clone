using Tumble.Simulation;
using UnityEngine;

namespace Tumble.Presentation
{
    // Projects a crisp Mario-style drop shadow onto the surface beneath the runner so landing
    // spots stay readable mid-jump. Read-only toward simulation (ADR-0001).
    public sealed class RunnerDropShadow : MonoBehaviour
    {
        [SerializeField] float baseDiameter = 0.95f;
        [SerializeField] float minDiameter = 0.48f;
        [SerializeField] float maxHeight = 16f;
        [SerializeField] float baseAlpha = 0.55f;
        [SerializeField] float minAlpha = 0.16f;
        [SerializeField] float surfaceOffset = 0.025f;

        PlayerMotor motor;
        LayerMask groundMask;
        Transform shadowTransform;
        MeshRenderer shadowRenderer;
        Material shadowMaterial;
        Texture2D shadowTexture;
        Mesh shadowMesh;

        void Awake()
        {
            motor = GetComponentInParent<PlayerMotor>();
            groundMask = BuildGroundMask();
            BuildShadowVisual();
        }

        void OnDestroy()
        {
            if (shadowTransform != null)
                Destroy(shadowTransform.gameObject);
            if (shadowMaterial != null)
                Destroy(shadowMaterial);
            if (shadowTexture != null)
                Destroy(shadowTexture);
            if (shadowMesh != null)
                Destroy(shadowMesh);
        }

        void LateUpdate()
        {
            if (motor == null || shadowRenderer == null)
                return;

            Vector3 origin = motor.Position + Vector3.up * 0.5f;
            if (!Physics.SphereCast(origin, 0.18f, Vector3.down, out RaycastHit hit, maxHeight + 0.5f,
                    groundMask, QueryTriggerInteraction.Ignore))
            {
                shadowRenderer.enabled = false;
                return;
            }

            shadowRenderer.enabled = true;
            float height = Mathf.Max(0f, motor.Position.y - hit.point.y);
            float t = Mathf.Clamp01(height / Mathf.Max(0.01f, maxHeight));

            float diameter = Mathf.Lerp(baseDiameter, minDiameter, t);
            float alpha = Mathf.Lerp(baseAlpha, minAlpha, t);

            shadowTransform.SetPositionAndRotation(
                hit.point + hit.normal * surfaceOffset,
                Quaternion.FromToRotation(Vector3.up, hit.normal));
            shadowTransform.localScale = new Vector3(diameter, 1f, diameter);
            shadowMaterial.color = new Color(0f, 0f, 0f, alpha);
        }

        void BuildShadowVisual()
        {
            var go = new GameObject("DropShadowQuad");
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            go.transform.SetParent(motor != null ? motor.transform : transform, false);

            shadowMesh = BuildHorizontalQuad();
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = shadowMesh;

            shadowTexture = BuildRadialBlobTexture(64);
            Shader shader = Shader.Find("Sprites/Default");
            shadowMaterial = new Material(shader)
            {
                mainTexture = shadowTexture,
                color = new Color(0f, 0f, 0f, baseAlpha),
            };

            shadowRenderer = go.AddComponent<MeshRenderer>();
            shadowRenderer.sharedMaterial = shadowMaterial;
            shadowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadowRenderer.receiveShadows = false;

            shadowTransform = go.transform;
        }

        static LayerMask BuildGroundMask()
        {
            int mask = 0;
            int ground = LayerMask.NameToLayer("Ground");
            int obstacle = LayerMask.NameToLayer("Obstacle");
            if (ground >= 0) mask |= 1 << ground;
            if (obstacle >= 0) mask |= 1 << obstacle;
            return mask != 0 ? mask : ~0;
        }

        static Mesh BuildHorizontalQuad()
        {
            var mesh = new Mesh { name = "DropShadowQuadMesh" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f, -0.5f),
            };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f),
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return mesh;
        }

        static Texture2D BuildRadialBlobTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float alpha = Mathf.SmoothStep(1f, 0f, r);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
