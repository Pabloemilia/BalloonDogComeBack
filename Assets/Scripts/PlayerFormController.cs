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
    private BalloonSizeController balloonSize;
    private AirController airController;
    private BalloonDogSkinSwitcher skinSwitcher;
    private BalloonDogRotorBackMount backMount;
    private Vector3 mountBase;
    private Material mountMaterial;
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
        balloonSize = GetComponent<BalloonSizeController>();
        airController = GetComponent<AirController>();
        skinSwitcher = GetComponent<BalloonDogSkinSwitcher>();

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
            backMount = null;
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
        // The capsule now scales about its feet. Keep its flight center at the original altitude.
        float centerShift = balloonSize != null ? balloonSize.CenterShiftY : 0f;
        float heightDifference = flightHeight - (playerRigidbody.position.y + centerShift);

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

        if (backMount != null) backMount.ForgetConnector();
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
        mountMaterial = mount.GetComponent<MeshRenderer>().sharedMaterial;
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

        // Keep the legacy hub detail and use its stem as the connector seat.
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

        if (backMount == null)
        {
            backMount = rotorVisual.GetComponent<BalloonDogRotorBackMount>();
            if (backMount == null) backMount = rotorVisual.gameObject.AddComponent<BalloonDogRotorBackMount>();
        }

        Transform model = skinSwitcher != null && skinSwitcher.ActiveSkinInstance != null
            ? skinSwitcher.ActiveSkinInstance.transform
            : transform.Find("BalloonDogModel");
        backMount.Configure(model, mountBase, mountMaterial);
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
