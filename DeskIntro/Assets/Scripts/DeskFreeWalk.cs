using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class DeskFreeWalk : MonoBehaviour
{
    // Camera height is measured from the player’s feet, including after a load.
    private const float EyeHeight = 1.53f;
    private CharacterController controller;
    private Camera view;
    private float pitch;
    private float verticalSpeed;
    private Material groundMaterial;
    private bool locked;
    private HouseCleaningMission mission;
    private float stepDistance, bobPhase;
    public void SetCursorLocked(bool value)
    {
        LockCursor(value);
    }

    public void RestorePose(Vector3 position, float yaw, float savedPitch)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        view.transform.localPosition = Vector3.up * EyeHeight;
        pitch = Mathf.Clamp(savedPitch, -85, 85);
        view.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        verticalSpeed = 0;
        controller.enabled = true;
    }

    [SerializeField, Min(0f)]
    private float walkSpeed = 2.6f;
    [SerializeField, Min(0f)]
    private float sprintSpeed = 4.6f;
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        view = GetComponentInChildren<Camera>();
        if (view == null) return;
        mission = view.GetComponent<HouseCleaningMission>();
        HallArtDirection.Lighting();
        LockCursor(true);
    }

    public static void Begin(Camera introCamera)
    {
        var player = new GameObject("Free Walk Player");
        player.transform.position = HouseBlockout.EntrySpawn;
        var controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.3f;
        controller.center = Vector3.up * 0.9f;
        var walk = player.AddComponent<DeskFreeWalk>();
        walk.controller = controller;
        var cameraObject = new GameObject("Free Walk Camera");
        cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = Vector3.up * EyeHeight;
        cameraObject.tag = "MainCamera";
        walk.view = cameraObject.AddComponent<Camera>();
        walk.view.fieldOfView = 70f;
        walk.view.clearFlags = CameraClearFlags.SolidColor;
        walk.view.backgroundColor = new Color(0.30f, 0.35f, 0.42f);
        walk.view.farClipPlane = 250f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<HouseContactShadows>();
        introCamera.gameObject.SetActive(false);
        foreach (string name in new[]{"Study", "Desk Props", "Lighting", "Desktop computer"})
        {
            var group = GameObject.Find(name);
            if (group != null)
                group.SetActive(false);
        }

        walk.groundMaterial = new Material(Shader.Find("Standard"));
        walk.groundMaterial.color = new Color(0.19f, 0.23f, 0.19f);
        walk.groundMaterial.SetFloat("_Glossiness", 0f);
        // Четыре участка земли оставляют проём под лестничной клеткой.
        void Ground(float left, float right, float near, float far)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "House grounds";
            ground.transform.position = new Vector3((left + right) / 2, -.025f, (near + far) / 2);
            ground.transform.localScale = new Vector3(right - left, .05f, far - near);
            ground.GetComponent<Renderer>().sharedMaterial = walk.groundMaterial;
        }
        Ground(-9, 0, -9, 9);
        Ground(3, 9, -9, 9);
        Ground(0, 3, -9, 4.2f);
        Ground(0, 3, 6, 9);
        var sun = new GameObject("Free Walk Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(24f, -38f, 0f);
        sun.intensity = 0.32f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.31f, 0.34f, 0.40f);
        QualitySettings.shadowDistance = 65f;
        QualitySettings.pixelLightCount = 8;
        QualitySettings.antiAliasing = 4;
        HallArtDirection.Lighting();
        HouseBlockout.Build();
        walk.mission = cameraObject.AddComponent<HouseCleaningMission>();
        walk.LockCursor(true);
    }

    private void Update()
    {
        if (transform.position.y < -8f)
        {
            controller.enabled = false;
            transform.position = HouseBlockout.EntrySpawn;
            verticalSpeed = 0;
            controller.enabled = true;
        }

        if (mission != null && mission.InputBlocked)
            return;
        if (!locked && Input.GetMouseButtonDown(0))
            LockCursor(true);
        if (locked)
        {
            transform.Rotate(0f, Input.GetAxisRaw("Mouse X") * 2f, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2f, -85f, 85f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 input = locked ? new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")) : Vector3.zero;
        bool sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        float speed = (sprinting ? sprintSpeed : walkSpeed) * (mission != null && mission.IsWorking ? .25f : 1);
        Vector3 movement = transform.TransformDirection(Vector3.ClampMagnitude(input, 1f)) * speed;
        verticalSpeed = controller.isGrounded ? -2f : verticalSpeed + Physics.gravity.y * Time.deltaTime;
        movement.y = verticalSpeed;
        var previous = transform.position;
        controller.Move(movement * Time.deltaTime);
        float traveled = Vector3.ProjectOnPlane(transform.position - previous, Vector3.up).magnitude;
        if (locked && controller.isGrounded && traveled > .0005f)
        {
            stepDistance += traveled;
            bobPhase += traveled * 5;
            if (stepDistance > (sprinting ? 1.35f : 1.1f))
            {
                stepDistance = 0;
                bool tile = (transform.position.x > 3 && transform.position.z > -.9f && transform.position.z < 2.8f) || (transform.position.x > 0 && transform.position.x < 3 && Mathf.Abs(transform.position.z) < .9f) || (transform.position.x < -4 && transform.position.z > -2.2f && transform.position.z < .2f);
                mission?.Audio?.Footstep(transform.position + Vector3.up * .12f, tile, sprinting);
            }
        }

        float bob = traveled > .0005f ? Mathf.Sin(bobPhase) * .008f : 0;
        view.transform.localPosition = Vector3.Lerp(view.transform.localPosition, Vector3.up * (EyeHeight + bob), Time.deltaTime * 12);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, sprinting && input.sqrMagnitude > .1f ? 73 : 70, Time.deltaTime * 4);
    }

    private void LockCursor(bool value)
    {
        locked = value;
        Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !value;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
            LockCursor(false);
    }

    private void OnDisable()
    {
        LockCursor(false);
    }

    private void OnDestroy()
    {
        if (groundMaterial != null)
            Destroy(groundMaterial);
    }
}
