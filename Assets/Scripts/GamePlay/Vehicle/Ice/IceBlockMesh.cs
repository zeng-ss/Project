using UnityEngine;

namespace CasualGame.CoffeeAway
{
    /// <summary>
    /// 运行时生成冰块网格：把球面采样后映射成"圆角方块"（superellipsoid），
    /// 顶点少、不需要任何美术资源，尺寸按杯子实际包围盒传入。
    /// </summary>
    public static class IceBlockMesh
    {
        private const int LatSegments = 18;
        private const int LonSegments = 24;

        // exponent 越小越方，0.3 左右是"圆角方盒"的观感
        private const float Exponent = 0.32f;

        private static Mesh s_Cached;
        private static Vector3 s_CachedSize;

        public static Mesh Get(Vector3 size)
        {
            if (s_Cached != null && (s_CachedSize - size).sqrMagnitude < 0.0001f) return s_Cached;

            s_Cached = Build(size);
            s_CachedSize = size;
            return s_Cached;
        }

        private static Mesh Build(Vector3 size)
        {
            Vector3 half = size * 0.5f;

            var vertices = new Vector3[(LatSegments + 1) * (LonSegments + 1)];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[LatSegments * LonSegments * 6];

            int vi = 0;
            for (int lat = 0; lat <= LatSegments; lat++)
            {
                float theta = Mathf.PI * lat / LatSegments;
                for (int lon = 0; lon <= LonSegments; lon++)
                {
                    float phi = 2f * Mathf.PI * lon / LonSegments;

                    var dir = new Vector3(
                        Mathf.Sin(theta) * Mathf.Cos(phi),
                        Mathf.Cos(theta),
                        Mathf.Sin(theta) * Mathf.Sin(phi));

                    // 球面方向 -> 圆角方块：|d|^exponent 保持符号
                    var p = new Vector3(
                        SignedPow(dir.x, Exponent) * half.x,
                        SignedPow(dir.y, Exponent) * half.y,
                        SignedPow(dir.z, Exponent) * half.z);

                    vertices[vi] = p;
                    uvs[vi] = new Vector2((float)lon / LonSegments, 1f - (float)lat / LatSegments);
                    vi++;
                }
            }

            int ti = 0;
            for (int lat = 0; lat < LatSegments; lat++)
            {
                for (int lon = 0; lon < LonSegments; lon++)
                {
                    int a = lat * (LonSegments + 1) + lon;
                    int b = a + LonSegments + 1;

                    triangles[ti++] = a;
                    triangles[ti++] = b;
                    triangles[ti++] = a + 1;

                    triangles[ti++] = a + 1;
                    triangles[ti++] = b;
                    triangles[ti++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "IceBlock" };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static float SignedPow(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);
    }
}
