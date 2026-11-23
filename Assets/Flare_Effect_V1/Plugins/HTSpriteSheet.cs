// HTSpriteSheet v1.0 (July 2012)
// HTSpriteSheet.cs library is copyright (c) of Hedgehog Team
// Please send feedback or bug reports to npoursin@hotmail.com
//
// 2026-11 适配 Unity 6：把已删除的 API 换成现代写法（renderer / gameObject.light / 字符串版 GetComponent 等），
// 公开字段名保持不变，导入包里的预制体序列化数据可以继续用。

using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// HTSpriteSheet allows the creation of a particle and play an animated sprite from spritesheet.
/// </summary>
public class HTSpriteSheet : MonoBehaviour
{
    #region enumeration
    /// <summary>
    /// The rendering mode for particles..
    /// </summary>
    public enum CameraFacingMode
    {
        /// <summary>
        /// Render the particles as billboards facing the camera with tag "MainCamera". (Default)
        /// </summary>
        BillBoard,

        /// <summary>
        /// Render the particles as billboards always facing up along the y-Axis.
        /// </summary>
        Horizontal,

        /// <summary>
        /// Render the particles as billboards always facing up along the X-Axis.
        /// </summary>
        Vertical,

        /// <summary>
        /// The particle never facinc up the camera.
        /// </summary>
        Never
    };
    #endregion

    #region public properties

    /// <summary>
    /// The sprite sheet material.
    /// </summary>
    public Material spriteSheetMaterial;

    /// <summary>
    /// The number of sprtie on the spritesheet.
    /// </summary>
    public int spriteCount;

    /// <summary>
    /// The uv animation tile x.
    /// </summary>
    public int uvAnimationTileX;

    /// <summary>
    /// The uv animation tile y.
    /// </summary>
    public int uvAnimationTileY;

    /// <summary>
    /// The number of images per second to play animation
    /// </summary>
    public int framesPerSecond;

    /// <summary>
    /// The initial size of the explosion
    /// </summary>
    public Vector3 size = new Vector3(1, 1, 1);

    /// <summary>
    /// The speed growing.
    /// </summary>
    public float speedGrowing;

    /// <summary>
    /// Applied a rondom rotation on z-Axis.
    /// </summary>
    public bool randomRotation;

    /// <summary>
    /// The is one shot animation.
    /// </summary>
    public bool isOneShot = true;

    /// <summary>
    /// The billboarding mode
    /// </summary>
    public CameraFacingMode billboarding; // Bilboardin mode

    /// <summary>
    /// The add light effect.
    /// </summary>
    public bool addLightEffect = false;

    /// <summary>
    /// The light range.
    /// </summary>
    public float lightRange;

    /// <summary>
    /// The color of the light.
    /// </summary>
    public Color lightColor;

    /// <summary>
    /// The light fade speed.
    /// </summary>
    public float lightFadeSpeed = 1;

    #endregion

    #region private properties
    /// <summary>
    /// The material with the sprite speed.
    /// </summary>
    private Material mat;

    /// <summary>
    /// The mesh.
    /// </summary>
    private Mesh mesh;

    /// <summary>
    /// The mesh render.
    /// </summary>
    private MeshRenderer meshRender;

    /// <summary>
    /// The audio source.
    /// </summary>
    private AudioSource soundEffect;

    /// <summary>
    /// The start time of the explosion
    /// </summary>
    private float startTime;

    /// <summary>
    /// The main camera.
    /// </summary>
    private Camera mainCam;

    /// <summary>
    /// The effect end.
    /// </summary>
    private bool effectEnd = false;

    /// <summary>
    /// The random Z angle.
    /// </summary>
    private float randomZAngle;

    /// <summary>
    /// 附加的点光源（addLightEffect 打开时才有）
    /// </summary>
    private Light effectLight;

    #endregion

    #region MonoBehaviour methods

    /// <summary>
    /// Awake this instance.
    /// </summary>
    void Awake()
    {
        // Creation of the particle
        CreateParticle();

        // We search the main camera
        mainCam = Camera.main;

        // do we have sound effect ?
        soundEffect = GetComponent<AudioSource>();

        // Add light
        if (addLightEffect)
        {
            effectLight = gameObject.AddComponent<Light>();
            effectLight.color = lightColor;
            effectLight.range = lightRange;
        }

        meshRender.enabled = false;
    }

    // Use this for initialization
    void Start()
    {
        startTime = Time.time;
        transform.localScale = size;

        if (randomRotation)
        {
            randomZAngle = Random.Range(-180.0f, 180.0f);
        }
        else
        {
            randomZAngle = 0;
        }
    }

    /// <summary>
    /// Update this instance.
    /// </summary>
    void Update()
    {
        bool end = false;

        Camera_BillboardingMode();

        // Calculate index
        float index = (Time.time - startTime) * framesPerSecond;

        if ((index <= spriteCount || !isOneShot) && !effectEnd)
        {
            // repeat when exhausting all frames
            index = index % (uvAnimationTileX * uvAnimationTileY);

            if (index == spriteCount)
            {
                startTime = Time.time;
                index = 0;
            }

            // Size of every tile
            Vector2 tileSize = new Vector2(1.0f / uvAnimationTileX, 1.0f / uvAnimationTileY);

            // split into horizontal and vertical index
            float uIndex = Mathf.Floor(index % uvAnimationTileX);
            float vIndex = Mathf.Floor(index / uvAnimationTileX);

            // build offset
            Vector2 offset = new Vector2(uIndex * tileSize.x, 1.0f - tileSize.y - vIndex * tileSize.y);

            Material material = meshRender.material;
            material.SetTextureOffset("_MainTex", offset);
            material.SetTextureScale("_MainTex", tileSize);

            // growing
            transform.localScale += new Vector3(speedGrowing, speedGrowing, speedGrowing) * Time.deltaTime;
            meshRender.enabled = true;
        }
        else
        {
            effectEnd = true;
            meshRender.enabled = false;
            end = true;

            if (soundEffect)
            {
                if (soundEffect.isPlaying)
                {
                    end = false;
                }
            }

            if (addLightEffect && effectLight != null && end)
            {
                if (effectLight.intensity > 0)
                {
                    end = false;
                }
            }

            if (end)
            {
                Destroy(gameObject);
            }
        }

        // Light effect
        if (addLightEffect && effectLight != null && lightFadeSpeed != 0)
        {
            effectLight.intensity -= lightFadeSpeed * Time.deltaTime;
        }
    }

    #endregion

    #region private methods

    /// <summary>
    /// Creates the particle.
    /// </summary>
    void CreateParticle()
    {
        var meshFilter = gameObject.AddComponent<MeshFilter>();
        if (meshFilter.sharedMesh == null)
        {
            var quad = new Mesh();
            quad.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f)
            };
            quad.triangles = new int[] { 0, 1, 2, 2, 3, 0 };
            quad.uv = new Vector2[]
            {
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f)
            };
            quad.RecalculateNormals();
            meshFilter.sharedMesh = quad;
        }

        mesh = meshFilter.mesh;
        meshRender = gameObject.AddComponent<MeshRenderer>();

        meshRender.shadowCastingMode = ShadowCastingMode.Off;
        meshRender.receiveShadows = false;

        mat = spriteSheetMaterial;
        meshRender.sharedMaterial = mat;
    }

    /// <summary>
    /// Camera_s the billboarding mode.
    /// </summary>
    void Camera_BillboardingMode()
    {
        // Never：不朝向相机，只保留 Z 轴的随机角度（和原版行为一致）
        if (mainCam != null && billboarding != CameraFacingMode.Never)
        {
            Vector3 lookAtVector = mainCam.transform.position - transform.position;

            switch (billboarding)
            {
                case CameraFacingMode.BillBoard:
                    transform.LookAt(transform.position + lookAtVector);
                    break;
                case CameraFacingMode.Horizontal:
                    lookAtVector.y = 0f;
                    transform.LookAt(transform.position + lookAtVector);
                    break;
                case CameraFacingMode.Vertical:
                    lookAtVector.x = 0f;
                    transform.LookAt(transform.position + lookAtVector);
                    break;
            }
        }

        transform.eulerAngles = new Vector3(transform.eulerAngles.x, transform.eulerAngles.y, randomZAngle);
    }

    #endregion
}
