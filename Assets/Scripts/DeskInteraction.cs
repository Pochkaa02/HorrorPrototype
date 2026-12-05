using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DeskInteraction : MonoBehaviour
{
    public bool HasHouseKeys
    {
        get;
        private set;
    }

    private readonly List<Transform> targets = new List<Transform>();
    private readonly List<GameObject> outlines = new List<GameObject>();
    private Transform hovered;
    private float baseYaw;
    private float basePitch;
    private float yaw;
    private float pitch;
    private bool busy;
    private bool inspecting;
    private Vector3 home;
    private Quaternion homeRotation;
    private Material outlineMaterial;
    private bool leaving;
    private float exitFade;
    private float objectiveTime;
    private GUIStyle objectiveStyle;
    private GUIStyle objectiveLabelStyle;
    private DeskDrawer drawer;
    private void Start()
    {
        DeskComputer.Install();
        DeskDrawer.Install();
        drawer = FindFirstObjectByType<DeskDrawer>();
        baseYaw = transform.eulerAngles.y;
        basePitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
        foreach (string name in new[]{"Death notice", "House keys", "Phone", "Coffee mug", "Desk lamp", "Desktop computer", "office-desk_drawer"})
        {
            var obj = GameObject.Find(name);
            if (obj == null)
                continue;
            targets.Add(obj.transform);
            foreach (var mesh in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.name == "Coffee steam" || !mesh.GetComponent<Renderer>().enabled)
                    continue;
                if (mesh.GetComponent<Collider>() != null)
                    continue;
                var collider = mesh.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh.sharedMesh;
            }
        }

        outlineMaterial = new Material(Resources.Load<Shader>("InteractionOutline"));
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        objectiveTime += Time.deltaTime;
        if (leaving)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (busy)
            return;
        if (inspecting)
        {
            if (Input.GetKeyDown(KeyCode.E))
                StartCoroutine(ReturnCamera());
            return;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw = Mathf.Clamp(yaw + Input.GetAxisRaw("Mouse X") * 1.5f, -65f, 65f);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 1.5f, -45f, 45f);
            transform.rotation = Quaternion.Euler(basePitch + pitch, baseYaw + yaw, 0f);
        }

        Transform target = null;
        if (Physics.Raycast(transform.position, transform.forward, out var hit, 3f))
        {
            for (var candidate = hit.transform; candidate != null; candidate = candidate.parent)
            {
                if (!targets.Contains(candidate))
                    continue;
                if (candidate.TryGetComponent<DeskComputer>(out var computer) && computer.PoweredOn)
                    break;
                if (candidate.name == "House keys" && drawer != null && (!drawer.IsOpen || drawer.IsMoving))
                    break;
                target = candidate;
                break;
            }
        }

        if (target != hovered)
        {
            ClearOutline();
            hovered = target;
            if (hovered != null)
                Highlight();
        }

        if (hovered != null && Input.GetKeyDown(KeyCode.E))
        {
            if (hovered.TryGetComponent<DeskDrawer>(out var selectedDrawer))
            {
                ClearOutline();
                selectedDrawer.Toggle();
                hovered = null;
            }
            else if (hovered.name == "House keys")
            {
                HasHouseKeys = true;
                StoryInventory.CollectHouseKeys();
                ClearOutline();
                hovered.gameObject.SetActive(false);
                hovered = null;
                StartCoroutine(LeaveDesk());
            }
            else if (hovered.name == "Desk lamp")
            {
                var light = GameObject.Find("Warm desk light").GetComponent<Light>();
                light.enabled = !light.enabled;
                var bulb = hovered.Find("Frosted bulb");
                if (bulb != null)
                    bulb.GetComponent<Renderer>().enabled = light.enabled;
            }
            else if (hovered.name == "Desktop computer")
            {
                hovered.GetComponent<DeskComputer>().PowerOn();
                ClearOutline();
                hovered = null;
            }
            else if (hovered.name == "Coffee mug")
                StartCoroutine(Drink(hovered));
            else
                StartCoroutine(Inspect(hovered));
        }
    }

    private IEnumerator Inspect(Transform item)
    {
        busy = true;
        ClearOutline();
        home = transform.position;
        homeRotation = transform.rotation;
        Vector3 position = item.position + Vector3.up * 0.36f - item.forward * 0.035f;
        Quaternion rotation = Quaternion.LookRotation(item.position - position, item.forward);
        yield return MoveCamera(position, rotation);
        inspecting = true;
        busy = false;
    }

    private IEnumerator ReturnCamera()
    {
        busy = true;
        yield return MoveCamera(home, homeRotation);
        inspecting = false;
        busy = false;
        hovered = null;
    }

    private IEnumerator MoveCamera(Vector3 position, Quaternion rotation)
    {
        Vector3 origin = transform.position;
        Quaternion original = transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(origin, position, progress), Quaternion.Slerp(original, rotation, progress));
            yield return null;
        }

        transform.SetPositionAndRotation(position, rotation);
    }

    private IEnumerator Drink(Transform mug)
    {
        busy = true;
        ClearOutline();
        Vector3 origin = mug.position;
        Quaternion rotation = mug.rotation;
        Vector3 sip = transform.position + transform.forward * 0.19f - transform.up * 0.17f;
        Quaternion tilt = transform.rotation * Quaternion.Euler(-32f, 0f, 0f);
        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
        {
            float blend = t < 0.8f ? Mathf.SmoothStep(0f, 1f, t / 0.8f) : 1f - Mathf.SmoothStep(0f, 1f, (t - 1.7f) / 0.8f);
            mug.SetPositionAndRotation(Vector3.Lerp(origin, sip, blend), Quaternion.Slerp(rotation, tilt, blend));
            yield return null;
        }

        mug.SetPositionAndRotation(origin, rotation);
        hovered = null;
        busy = false;
    }

    private void Highlight()
    {
        foreach (var mesh in hovered.GetComponentsInChildren<MeshFilter>())
        {
            if (mesh.name == "Coffee steam" || !mesh.GetComponent<Renderer>().enabled)
                continue;
            if (hovered.GetComponent<DeskDrawer>() != null && (mesh.transform.IsChildOf(hovered.Find("Drawer contents")) || mesh.transform.IsChildOf(targets.Find(item => item.name == "House keys"))))
                continue;
            var outline = new GameObject("Interaction outline");
            outline.transform.SetParent(mesh.transform, false);
            outline.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            var renderer = outline.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = outlineMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            outlines.Add(outline);
        }
    }

    private void ClearOutline()
    {
        foreach (var outline in outlines)
            Destroy(outline);
        outlines.Clear();
    }

    private IEnumerator LeaveDesk()
    {
        leaving = true;
        busy = true;
        float elapsed = 0f;
        while (elapsed < 2.4f)
        {
            elapsed += Time.deltaTime;
            exitFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 0.65f) / 1.25f));
            yield return null;
        }

        HouseTravel.Enter(false);
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        float scale = Screen.height / 1080f;
        objectiveStyle ??= new GUIStyle(GUI.skin.label)
        {font = Resources.Load<Font>("ObjectiveFont"), normal = {textColor = new Color(0.94f, 0.92f, 0.86f)}};
        objectiveLabelStyle ??= new GUIStyle(objectiveStyle);
        objectiveStyle.fontSize = Mathf.Max(17, Mathf.RoundToInt(30 * scale));
        objectiveLabelStyle.fontSize = Mathf.Max(11, Mathf.RoundToInt(15 * scale));
        Color previous = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -10;
        float arrival = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((objectiveTime - 0.4f) / 1.1f));
        GUI.color = new Color(1, 1, 1, arrival * (1f - exitFade));
        float left = Screen.width * 0.055f;
        float top = Screen.height * 0.11f + (1 - arrival) * 12f * scale;
        GUI.Label(new Rect(left, top, Screen.width * 0.65f, 30 * scale), HasHouseKeys ? "ЦЕЛЬ ВЫПОЛНЕНА" : "НОВАЯ ЦЕЛЬ", objectiveLabelStyle);
        GUI.Label(new Rect(left, top + 32 * scale, Screen.width * 0.7f, 55 * scale), HasHouseKeys ? "Ключи от дома получены" : drawer != null && !drawer.IsOpen ? "Осмотреть стол" : "Возьмите ключи", objectiveStyle);
        if (!leaving)
        {
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width / 2f - 3f, Screen.height / 2f - 8f, 20f, 20f), "·");
            GUI.Label(new Rect(left, Screen.height - 65 * scale, Screen.width * 0.8f, 40 * scale), inspecting ? "E — вернуться" : hovered != null ? hovered.TryGetComponent<DeskDrawer>(out var selectedDrawer) ? selectedDrawer.IsOpen ? "E — закрыть ящик" : "E — открыть ящик" : "E — взаимодействовать" : "", objectiveLabelStyle);
        }

        if (exitFade > 0f)
        {
            GUI.color = new Color(0, 0, 0, exitFade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }

        GUI.color = previous;
        GUI.depth = depth;
    }

    private void OnDestroy()
    {
        ClearOutline();
        if (outlineMaterial != null)
            Destroy(outlineMaterial);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
