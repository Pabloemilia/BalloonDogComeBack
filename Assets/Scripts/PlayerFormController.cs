using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AirController))]
public sealed class PlayerFormController : MonoBehaviour
{
    [Header("Double Tap")]
    [SerializeField, Min(0.1f)] private float doubleTapWindow = 0.32f;
    [SerializeField, Min(1f)] private float maximumTapDistance = 140f;

    [Header("Helicopter Settings")]
    [SerializeField, Min(1f)] private float flightHeight = 3.8f;
    [SerializeField, Min(0.1f)] private float verticalResponsiveness = 6f;
    [SerializeField, Min(0.1f)] private float maximumVerticalSpeed = 8f;
    [SerializeField, Min(0f)] private float airDrainPerSecond = 18f;
    [SerializeField] private Transform rotorVisual;

    private Rigidbody playerRigidbody;
    private AirController airController;
    private BalloonDogSkinSwitcher skinSwitcher;
    private BalloonSizeController sizeController;
    private Transform rotorAnchorModel;
    private Vector3 headContact;
    private Quaternion headRestRotorRotation;
    private Vector3 mountBase;
    private Transform spinningRotor;
    private Transform counterRotor;
    private BalloonDogCategoryRotor.Variant rotorVariant;
    private float lastTapTime = -10f;
    private Vector2 lastTapPosition;

    private static Material cyanBalloonMaterial;
    private static Material pinkBalloonMaterial;
    private static Material yellowBalloonMaterial;
    private static Material stringMaterial;

    public bool IsHelicopterActive { get; private set; }

    private void Awake()
    {
        playerRigidbody = GetComponent<Rigidbody>();
        airController = GetComponent<AirController>();
        skinSwitcher = GetComponent<BalloonDogSkinSwitcher>();
        sizeController = GetComponent<BalloonSizeController>();

        if (rotorVisual != null)
        {
            RefreshRotor();
            rotorVisual.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (skinSwitcher != null)
        {
            skinSwitcher.SkinChanged += OnSkinChanged;
        }
    }

    private void OnSkinChanged(int index, GameObject skin)
    {
        if (IsHelicopterActive)
        {
            RefreshRotor();
            UpdateRotorAttachment();
            UpdateRotorVisibility();
        }
    }

    public void ConfigureRotor(Transform rotor)
    {
        if (rotorVisual != rotor)
        {
            if (rotorVisual != null) rotorVisual.gameObject.SetActive(false);
            spinningRotor = null;
            counterRotor = null;
        }

        rotorVisual = rotor;

        if (rotorVisual == null)
        {
            return;
        }

        RefreshRotor();
        UpdateRotorVisibility();
        if (IsHelicopterActive) UpdateRotorAttachment();
    }

    private void Update()
    {
        DetectDoubleTap();

        if (!IsHelicopterActive)
        {
            return;
        }

        bool gameRunning =
            GameManager.Instance == null ||
            !GameManager.Instance.IsGameOver;

        if (!gameRunning ||
            airController == null ||
            airController.IsEmpty)
        {
            SetHelicopterActive(false);
            return;
        }

        // Eski davranış: helikopter saniyede 18 hava tüketir.
        airController.RemoveAir(airDrainPerSecond * Time.deltaTime);

        if (spinningRotor != null)
        {
            spinningRotor.Rotate(
                0f,
                620f * Time.deltaTime,
                0f,
                Space.Self);
            if (counterRotor != null)
            {
                counterRotor.Rotate(0f, -620f * Time.deltaTime, 0f, Space.Self);
            }
        }
    }

    private void FixedUpdate()
    {
        if (!IsHelicopterActive)
        {
            return;
        }

        Vector3 velocity = playerRigidbody.linearVelocity;
        float heightDifference =
            flightHeight - playerRigidbody.position.y;

        velocity.y = Mathf.Clamp(
            heightDifference * verticalResponsiveness,
            -maximumVerticalSpeed,
            maximumVerticalSpeed);

        playerRigidbody.linearVelocity = velocity;
    }

    public void ToggleHelicopter()
    {
        bool gameRunning =
            GameManager.Instance == null ||
            !GameManager.Instance.IsGameOver;

        if (!gameRunning)
        {
            return;
        }

        if (!IsHelicopterActive &&
            (airController == null || airController.IsEmpty))
        {
            return;
        }

        SetHelicopterActive(!IsHelicopterActive);
    }

    public void ForceBalloonForm()
    {
        SetHelicopterActive(false);
    }

    public void SetHelicopterRequested(bool requested)
    {
        if (requested != IsHelicopterActive)
        {
            SetHelicopterActive(requested);
        }
    }

    private void DetectDoubleTap()
    {
        if (!TryGetPointerDown(
                out Vector2 pointerPosition,
                out int pointerId))
        {
            return;
        }

        if (IsPointerOverInterface(pointerId))
        {
            lastTapTime = -10f;
            return;
        }

        float now = Time.unscaledTime;
        bool withinTime =
            now - lastTapTime <= doubleTapWindow;

        bool withinDistance =
            Vector2.Distance(
                pointerPosition,
                lastTapPosition) <= maximumTapDistance;

        if (withinTime && withinDistance)
        {
            lastTapTime = -10f;
            ToggleHelicopter();
            return;
        }

        lastTapTime = now;
        lastTapPosition = pointerPosition;
    }

    private static bool TryGetPointerDown(
        out Vector2 pointerPosition,
        out int pointerId)
    {
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointerPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();

            pointerId =
                Touchscreen.current.primaryTouch.touchId.ReadValue();

            return true;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerPosition =
                Mouse.current.position.ReadValue();

            pointerId = -1;
            return true;
        }

        pointerPosition = default;
        pointerId = -1;
        return false;
    }

    private static bool IsPointerOverInterface(int pointerId)
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        return pointerId >= 0
            ? EventSystem.current.IsPointerOverGameObject(pointerId)
            : EventSystem.current.IsPointerOverGameObject();
    }

    private void SetHelicopterActive(bool active)
    {
        if (IsHelicopterActive != active)
        {
            if (active) GameAudioController.PlayTransform();
            else GameAudioController.PlayGlideExit();
        }

        IsHelicopterActive = active;
        playerRigidbody.useGravity = !active;

        if (active)
        {
            RefreshRotor();
            UpdateRotorAttachment();
        }
        else
        {
            Vector3 velocity = playerRigidbody.linearVelocity;
            velocity.y = Mathf.Min(velocity.y, 0f);
            playerRigidbody.linearVelocity = velocity;
        }

        UpdateRotorVisibility();
    }

    private void UpdateRotorVisibility()
    {
        if (rotorVisual != null)
        {
            rotorVisual.gameObject.SetActive(
                IsHelicopterActive && rotorVariant != BalloonDogCategoryRotor.Variant.Winged);
        }
    }

    private void RefreshRotor()
    {
        if (rotorVisual == null)
        {
            return;
        }

        BalloonDogCategoryRotor.Variant variant = BalloonDogCategoryRotor.ResolveVariant(GetActiveSkinId());
        if (variant == rotorVariant &&
            (spinningRotor != null || variant == BalloonDogCategoryRotor.Variant.Winged))
        {
            return;
        }

        for (int index = rotorVisual.childCount - 1;
             index >= 0;
             index--)
        {
            Transform child = rotorVisual.GetChild(index);
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        if (variant == BalloonDogCategoryRotor.Variant.Winged)
        {
            rotorVariant = variant;
            spinningRotor = null;
            counterRotor = null;
            return;
        }

        EnsureBalloonMaterials();
        rotorVisual.localRotation = Quaternion.identity;
        rotorVisual.localScale = Vector3.one;

        spinningRotor = BalloonDogCategoryRotor.Create(rotorVisual, variant, out counterRotor, out Transform mount);
        if (spinningRotor == null)
        {
            variant = BalloonDogCategoryRotor.Variant.Legacy;
            spinningRotor = new GameObject("Legacy Spinning Rotor").transform;
            spinningRotor.SetParent(rotorVisual, false);
            BuildLegacyRotor();
            mount = spinningRotor.Find("RotorString");
        }

        rotorVariant = variant;
        Bounds mountBounds = mount.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 bottom = new Vector3(mountBounds.center.x, mountBounds.min.y, mountBounds.center.z);
        mountBase = rotorVisual.InverseTransformPoint(mount.TransformPoint(bottom));
    }

    private void BuildLegacyRotor()
    {
        // Şişirilmiş yuvarlak göbek.
        CreateBalloonSphere(
            spinningRotor,
            "BalloonRotorHub",
            Vector3.zero,
            new Vector3(0.46f, 0.30f, 0.46f),
            yellowBalloonMaterial);

        // Dört ayrı uzun kapsül: tek parça çapraz çubuk yerine gerçek balon kolları.
        CreateBalloonCapsule(
            spinningRotor,
            "FrontBalloonBlade",
            new Vector3(0f, 0f, 0.76f),
            Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.28f, 0.72f, 0.28f),
            cyanBalloonMaterial);

        CreateBalloonCapsule(
            spinningRotor,
            "BackBalloonBlade",
            new Vector3(0f, 0f, -0.76f),
            Quaternion.Euler(90f, 0f, 0f),
            new Vector3(0.28f, 0.72f, 0.28f),
            cyanBalloonMaterial);

        CreateBalloonCapsule(
            spinningRotor,
            "RightBalloonBlade",
            new Vector3(0.76f, 0f, 0f),
            Quaternion.Euler(0f, 0f, 90f),
            new Vector3(0.28f, 0.72f, 0.28f),
            pinkBalloonMaterial);

        CreateBalloonCapsule(
            spinningRotor,
            "LeftBalloonBlade",
            new Vector3(-0.76f, 0f, 0f),
            Quaternion.Euler(0f, 0f, 90f),
            new Vector3(0.28f, 0.72f, 0.28f),
            pinkBalloonMaterial);

        // Kafaya bağlanan balon düğümü ve kısa ip.
        CreateBalloonSphere(
            spinningRotor,
            "BalloonKnot",
            new Vector3(0f, -0.25f, 0f),
            new Vector3(0.18f, 0.22f, 0.18f),
            yellowBalloonMaterial);

        CreateBalloonCapsule(
            spinningRotor,
            "RotorString",
            new Vector3(0f, -0.31f, 0f),
            Quaternion.identity,
            new Vector3(0.055f, 0.12f, 0.055f),
            stringMaterial);
    }

    public void UpdateRotorAttachment()
    {
        if (rotorVisual == null || rotorVariant == BalloonDogCategoryRotor.Variant.Winged) return;
        Transform model = skinSwitcher != null && skinSwitcher.ActiveSkinInstance != null
            ? skinSwitcher.ActiveSkinInstance.transform
            : transform.Find("BalloonDogModel");
        if (model == null) return;

        if (rotorAnchorModel != model)
        {
            rotorAnchorModel = model;
            headContact = model.InverseTransformPoint(FindHeadContact(model));
            headRestRotorRotation = Quaternion.Inverse(model.rotation) * transform.rotation;
        }

        float size = sizeController != null
            ? sizeController.VisibleSizeMultiplier / sizeController.MaximumSizeMultiplier
            : 1f;
        rotorVisual.localScale = Vector3.one * size;
        rotorVisual.rotation = model.rotation * headRestRotorRotation;
        // Seat the bottom of the actual mount against the head, not its mesh pivot.
        Vector3 seat = model.TransformPoint(headContact) - rotorVisual.up * (.025f * size);
        rotorVisual.position = seat - rotorVisual.TransformVector(mountBase);
    }

    private Vector3 FindHeadContact(Transform model)
    {
        Bounds body = default;
        bool hasBody = false;
        SkinnedMeshRenderer skinned = null;
        MeshFilter classic = null;
        float largestMeshHeight = 0f;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled ||
                renderer is TrailRenderer || renderer is ParticleSystemRenderer || renderer is LineRenderer) continue;
            Bounds bounds = renderer.bounds;
            if (renderer.name == "Head_Cranium")
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

            if (hasBody) body.Encapsulate(bounds);
            else body = bounds;
            hasBody = true;

            if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh != null) skinned = skin;
            if (bounds.size.y > largestMeshHeight && renderer.TryGetComponent(out MeshFilter filter) &&
                filter.sharedMesh != null && filter.sharedMesh.isReadable)
            {
                classic = filter;
                largestMeshHeight = bounds.size.y;
            }
        }

        if (!hasBody) return model.position + transform.up;
        Vector3 headCenter = body.center + transform.forward * (body.extents.z * .55f);
        if (skinned != null)
        {
            foreach (Transform bone in skinned.bones)
            {
                if (bone == null || !string.Equals(bone.name, "head", System.StringComparison.OrdinalIgnoreCase)) continue;
                headCenter = bone.position;
                break;
            }
            Mesh baked = new Mesh();
            skinned.BakeMesh(baked);
            Vector3 contact = FindCrown(baked.vertices, skinned.transform, headCenter, body);
            Destroy(baked);
            return contact;
        }

        if (classic != null)
            return FindCrown(classic.sharedMesh.vertices, classic.transform, headCenter, body);
        return new Vector3(headCenter.x, body.max.y, headCenter.z);
    }

    private Vector3 FindCrown(Vector3[] vertices, Transform meshTransform, Vector3 headCenter, Bounds body)
    {
        // Restrict the search to the head so costume accessories over the back
        // cannot become attachment points. Prefer the middle of the crown.
        float maxLateral = body.size.y * .16f;
        float maxDepth = body.size.y * .34f;
        float highest = float.NegativeInfinity;
        Vector3 up = transform.up;
        Vector3 right = transform.right;
        Vector3 forward = transform.forward;
        Vector3 crown = new Vector3(headCenter.x, body.max.y, headCenter.z);
        foreach (Vector3 vertex in vertices)
        {
            Vector3 point = meshTransform.TransformPoint(vertex);
            Vector3 offset = point - headCenter;
            float lateral = Mathf.Abs(Vector3.Dot(offset, right));
            if (lateral > maxLateral || Mathf.Abs(Vector3.Dot(offset, forward)) > maxDepth) continue;
            float height = Vector3.Dot(offset, up) - lateral * .45f;
            if (height <= highest) continue;
            highest = height;
            crown = point;
        }
        return crown;
    }

    private string GetActiveSkinId()
    {
        string activeSkinId = skinSwitcher != null ? skinSwitcher.CurrentSkinId : null;
        return string.IsNullOrEmpty(activeSkinId) ? BalloonDogEconomy.EquippedSkinId : activeSkinId;
    }

    private static void CreateBalloonSphere(
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Vector3 localScale,
        Material material)
    {
        GameObject part =
            GameObject.CreatePrimitive(PrimitiveType.Sphere);

        ConfigurePart(
            part,
            parent,
            objectName,
            localPosition,
            Quaternion.identity,
            localScale,
            material);
    }

    private static void CreateBalloonCapsule(
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale,
        Material material)
    {
        GameObject part =
            GameObject.CreatePrimitive(PrimitiveType.Capsule);

        ConfigurePart(
            part,
            parent,
            objectName,
            localPosition,
            localRotation,
            localScale,
            material);
    }

    private static void ConfigurePart(
        GameObject part,
        Transform parent,
        string objectName,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale,
        Material material)
    {
        part.name = objectName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = localRotation;
        part.transform.localScale = localScale;

        Renderer renderer = part.GetComponent<Renderer>();

        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = false;
        }

        Collider collider = part.GetComponent<Collider>();

        if (collider != null)
        {
            collider.enabled = false;
            Destroy(collider);
        }
    }

    private static void EnsureBalloonMaterials()
    {
        if (cyanBalloonMaterial != null &&
            pinkBalloonMaterial != null &&
            yellowBalloonMaterial != null &&
            stringMaterial != null)
        {
            return;
        }

        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit") ??
            Shader.Find("Standard");

        if (shader == null)
        {
            return;
        }

        cyanBalloonMaterial =
            CreateGlossyMaterial(
                shader,
                "BalloonRotor_Cyan",
                new Color(0.06f, 0.82f, 1f, 1f));

        pinkBalloonMaterial =
            CreateGlossyMaterial(
                shader,
                "BalloonRotor_Pink",
                new Color(1f, 0.30f, 0.60f, 1f));

        yellowBalloonMaterial =
            CreateGlossyMaterial(
                shader,
                "BalloonRotor_Yellow",
                new Color(1f, 0.72f, 0.10f, 1f));

        stringMaterial =
            CreateGlossyMaterial(
                shader,
                "BalloonRotor_String",
                new Color(0.92f, 0.92f, 1f, 1f));

    }

    private static Material CreateGlossyMaterial(
        Shader shader,
        string materialName,
        Color color)
    {
        Material material = new Material(shader);
        material.name = materialName;
        material.color = color;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.92f);
        }

        if (material.HasProperty("_Metallic"))
        {
            material.SetFloat("_Metallic", 0.02f);
        }

        return material;
    }

    private void OnDisable()
    {
        if (skinSwitcher != null)
        {
            skinSwitcher.SkinChanged -= OnSkinChanged;
        }

        IsHelicopterActive = false;

        if (playerRigidbody != null)
        {
            playerRigidbody.useGravity = true;
        }

        if (rotorVisual != null)
        {
            rotorVisual.gameObject.SetActive(false);
        }
    }
}
