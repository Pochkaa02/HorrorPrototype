using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    // У шкафа, раковины и света уже есть геометрия в GuestWC.
    // Плоскость стекла расположена на 2 мм перед чёрной вставкой шкафа.
    static readonly Vector3 GlassCenter = new Vector3(-.166f, 1.51f, 4.99f);
    const int ReflectionLayer = 30;
    const int GlassLayer = 29;
    Transform guestLinen;
    Transform reflectionActors, evan, stranger, strangerHead;
    Light guestLamp;
    float lampBrightness, previousFov;
    int previousMask;
    bool mirrorOpen, pullingCloth, inspectingMirror;
    Camera reflectionCamera;
    RenderTexture silverImage;
    Material silver, evanFace;
    GameObject glass;

    void SetupMirror()
    {
        var target = AddTarget("Зеркало над раковиной", HouseCleaningKind.Mirror,
            new Vector3(-.208f, 1.51f, 4.99f), new Vector3(.10f, .86f, .56f), "guest-mirror");
        var cabinet = GameObject.Find("Mother House Guest");
        if (cabinet == null) return;
        target.RelatedGeometry = cabinet.transform;
        var lamp = cabinet.transform.Find("Guest wall light");
        if (lamp != null) guestLamp = lamp.GetComponent<Light>();
        guestLinen = new GameObject("Gathered guest linen").transform;
        guestLinen.SetParent(cabinet.transform, false);
        guestLinen.SetPositionAndRotation(GlassCenter + Vector3.forward * .314f, Quaternion.identity);
        foreach (var piece in cabinet.GetComponentsInChildren<MeshRenderer>())
        {
            if (piece.name.StartsWith("Linen shroud", System.StringComparison.Ordinal))
                piece.transform.SetParent(guestLinen, true);
        }
    }

    void SetMirrorUncovered(bool uncovered)
    {
        mirrorOpen = uncovered;
        DrawLinen(uncovered ? 1 : 0);
    }

    void DrawLinen(float fraction)
    {
        if (guestLinen == null) return;
        float pull = Mathf.SmoothStep(0, 1, fraction);
        float lift = Mathf.Sin(pull * Mathf.PI);
        guestLinen.localScale = new Vector3(1 + .55f * pull, 1 - .075f * lift, 1 - .89f * pull);
        guestLinen.position = GlassCenter + new Vector3(-.048f * lift, .046f * lift, .314f);
    }

    // Вторую камеру включаем только при осмотре. Её ближняя плоскость отсекает
    // стену шкафа, а отдельный слой скрывает персонажей от основной камеры.
    void PrepareReflection()
    {
        silverImage = new RenderTexture(512, 820, 24) { name = "Guest mirror" };
        reflectionCamera = new GameObject("Inside the silver").AddComponent<Camera>();
        reflectionCamera.enabled = false;
        reflectionCamera.transform.SetParent(root.transform, false);
        reflectionCamera.transform.SetPositionAndRotation(new Vector3(.253f, 1.575f, 4.99f),
            Quaternion.LookRotation(Vector3.left));
        reflectionCamera.targetTexture = silverImage;
        reflectionCamera.clearFlags = CameraClearFlags.SolidColor;
        reflectionCamera.backgroundColor = Color.black;
        reflectionCamera.cullingMask = ~(1 << GlassLayer);
        reflectionCamera.useOcclusionCulling = false;
        reflectionCamera.nearClipPlane = .44f;
        reflectionCamera.farClipPlane = 4;
        reflectionCamera.depth = view.depth - 1;
        reflectionCamera.fieldOfView = 39;
        reflectionCamera.aspect = .46f / .738f;

        glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
        glass.name = "Tarnished silver";
        glass.layer = GlassLayer;
        glass.transform.SetParent(root.transform, false);
        glass.transform.SetPositionAndRotation(GlassCenter, Quaternion.Euler(0, 90, 0));
        glass.transform.localScale = new Vector3(.46f, .738f, 1);
        glass.GetComponent<Collider>().enabled = false;
        var pane = glass.GetComponent<Renderer>();
        pane.shadowCastingMode = ShadowCastingMode.Off;
        silver = new Material(Resources.Load<Shader>("SilverGlass"));
        materials.Add(silver);
        silver.mainTexture = silverImage;
        silver.SetTexture("_Patina", Resources.Load<Texture2D>("Laundry/Patina"));
        pane.sharedMaterial = silver;

        reflectionActors = new GameObject("Only in the glass").transform;
        reflectionActors.SetParent(root.transform, false);
        evan = MakeMirrorFigure(reflectionActors, false);
        stranger = CreateApparition(reflectionActors);
        strangerHead = stranger.Find("Head");
        foreach (var part in reflectionActors.GetComponentsInChildren<Transform>())
            part.gameObject.layer = ReflectionLayer;
    }

    void ShowMirror(bool finale)
    {
        if (inspectingMirror) return;
        inspectingMirror = true;
        pullingCloth = !mirrorOpen && !finale;
        previousFov = view.fieldOfView;
        previousMask = view.cullingMask;
        if (guestLamp != null) lampBrightness = guestLamp.intensity;
        view.cullingMask = (previousMask & ~(1 << ReflectionLayer)) | (1 << GlassLayer);
        if (reflectionCamera == null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            PrepareReflection();
        if (reflectionCamera != null)
        {
            reflectionActors.gameObject.SetActive(true);
            glass.SetActive(true);
            reflectionCamera.enabled = true;
        }
        TickMirror(0, finale);
    }

    void TickMirror(float elapsed, bool finale)
    {
        if (!inspectingMirror) return;
        if (pullingCloth && elapsed < .95f)
            DrawLinen(elapsed / .95f);
        else
            SetMirrorUncovered(true);

        float reveal = finale ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.5f, 3.3f, elapsed)) : 0;
        float twist = finale ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.43f, 3.57f, elapsed)) : 0;
        float impact = finale ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.05f, 4.36f, elapsed)) : 0;
        float recoil = impact * (1 - Mathf.InverseLerp(4.36f, 4.72f, elapsed));
        float breath = Mathf.Sin(elapsed * 2.4f);
        view.transform.SetPositionAndRotation(GlassCenter + new Vector3(-.65f + .05f * reveal,
            .004f * breath, .004f * Mathf.Sin(elapsed)), Quaternion.Euler(
            recoil * 1.6f * Mathf.Sin(elapsed * 49), 90, recoil * 3 * Mathf.Sin(elapsed * 28)));
        view.fieldOfView = 68 - 4 * reveal - 19 * impact;
        if (guestLamp != null)
            guestLamp.intensity = lampBrightness * (1 - .76f * reveal - .21f * impact);
        if (reflectionCamera == null) return;

        silver.SetFloat("_Tension", reveal);
        // Эван узнаёт улыбку из дневника только во втором отражении.
        evanFace.SetFloat("_Face", 1 + .45f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 2.75f, elapsed)) * (finale ? 1 : 0));
        evan.SetPositionAndRotation(new Vector3(-.80f, .093f + .005f * breath, 5.052f + .34f * impact),
            Quaternion.Euler(0, 93 + reveal * 12, 0));
        // Сначала лицо скрыто за затылком Эвана, затем выглядывает через плечо.
        stranger.gameObject.SetActive(finale && elapsed >= 1.5f);
        if (!finale) return;
        var behind = new Vector3(-1.54f + .30f * reveal, -.12f + .17f * reveal, 5.10f - .29f * reveal);
        stranger.SetPositionAndRotation(Vector3.Lerp(behind, new Vector3(-.38f, -.10f, 4.99f), impact),
            Quaternion.Euler(0, 90 - 6 * (1 - impact), 0));
        strangerHead.localRotation = Quaternion.Euler(16 * (1 - reveal) - 6 * impact,
            2 * breath, Mathf.Lerp(-3 - 25 * twist, 7, impact));
    }

    void HideMirror()
    {
        if (!inspectingMirror) return;
        inspectingMirror = false;
        SetMirrorUncovered(true);
        view.fieldOfView = previousFov;
        view.cullingMask = previousMask;
        if (guestLamp != null) guestLamp.intensity = lampBrightness;
        if (reflectionCamera == null) return;
        reflectionCamera.enabled = false;
        reflectionActors.gameObject.SetActive(false);
        glass.SetActive(false);
    }

    void ReleaseMirror()
    {
        if (reflectionCamera != null) reflectionCamera.targetTexture = null;
        if (silverImage != null)
        {
            silverImage.Release();
            Destroy(silverImage);
        }
    }

    // Начало координат фигуры у ног. Лицо направлено по локальной оси Z.
    internal Transform CreateApparition(Transform parent) => MakeMirrorFigure(parent, true);

    Transform MakeMirrorFigure(Transform parent, bool haunting)
    {
        var figure = new GameObject(haunting ? "The visitor" : "Evan").transform;
        figure.SetParent(parent, false);
        var hair = FigureFinish(new Color(.041f, .035f, .034f));
        var fabric = FigureFinish(haunting ? new Color(.073f, .079f, .084f) : new Color(.109f, .148f, .151f));
        var flesh = FigureFinish(haunting ? new Color(.82f, .79f, .69f) : new Color(.36f, .267f, .215f));
        var face = FigureFinish(flesh.color);
        face.SetFloat("_Face", haunting ? 2 : 1);
        if (!haunting) evanFace = face;
        var head = new GameObject("Head").transform;
        head.SetParent(figure, false);
        head.localPosition = new Vector3(0, haunting ? 1.675f : 1.543f, .037f);

        if (haunting)
        {
            Sculpt(figure, "Gathered hem", fabric, true,
                (6,285,191,0), (129,281,170,0), (890,182,115,0), (1150,144,90,0),
                (1340,175,114,10), (1435,197,97,0), (1472,167,84,0), (1502,55,53,0));
            Sculpt(figure, "Neck", flesh, false, (1470,51,48,0), (1638,43,52,21));
            for (int side = -1; side <= 1; side += 2)
            {
                var sleeve = Sculpt(figure, "Sleeve", fabric, true,
                    (538,49,59,68), (865,41,71,-20), (1310,60,78,0), (1452,36,47,0), (1462,0,0,0));
                var hand = Sculpt(figure, "Hand", flesh, false,
                    (346,1,1,78), (411,17,28,92), (489,27,42,76), (580,22,32,63));
                hand.localPosition = Vector3.right * (.223f * side);
                sleeve.localPosition = Vector3.right * (.223f * side);
                sleeve.localRotation = Quaternion.Euler(0, 0, side * 2);
            }
        }
        else
        {
            Sculpt(figure, "Overcoat", fabric, true, (590,244,135,0), (1158,235,152,0),
                (1295,238,141,0), (1330,211,113,0), (1363,111,86,0), (1375,62,70,0));
            Sculpt(figure, "Collar", fabric, false, (1328,116,94,0), (1418,98,93,-10), (1422,85,78,-10));
            Sculpt(figure, "Neck", flesh, false, (1338,72,61,0), (1493,62,72,20));
        }
        Sculpt(head, "Face", face, false, (-115,2,7,53), (-108,31,44,40), (-86,56,65,21),
            (-66,68,77,11), (-37,75,90,1), (-18,81,96,0), (8,81,94,0),
            (27,84,100,0), (66,83,98,-2), (103,69,76,-4), (121,40,47,-4), (128,1,1,0));
        if (haunting)
        {
            head.localScale = new Vector3(1,1.18f,1);
            Sculpt(head, "Veil", hair, true, (-468,148,72,-55), (-210,136,100,-53),
                (-38,117,91,-37), (63,102,100,-21), (115,80,87,-10), (141,1,1,0));
        }
        Sculpt(head, "Crown", hair, haunting, (63,87,104,-4), (97,88,102,-2),
            (124,73,89,-10), (139,51,63,-7), (150,1,1,-7));
        for (int side = -1; side <= 1; side += 2)
        {
            var lockOfHair = haunting
                ? Sculpt(head, "Falling hair", hair, true, (-360,2,10,75), (-261,32,31,43),
                    (-120,29,53,53), (12,19,58,25), (64,19,48,9), (114,4,43,-5))
                : Sculpt(head, "Temple", hair, false, (-14,5,14,27), (42,14,53,5), (95,6,40,0));
            lockOfHair.localPosition = Vector3.right * (side * .076f);
            if (haunting) lockOfHair.localRotation = Quaternion.Euler(0, 0, side * 7);
        }
        return figure;
    }

    Material FigureFinish(Color tint)
    {
        var surface = new Material(Resources.Load<Shader>("ReflectedFigure")) { color = tint };
        surface.SetTexture("_Patina", Resources.Load<Texture2D>("Laundry/Patina"));
        materials.Add(surface);
        return surface;
    }

    // Горизонтальные сечения заданы в миллиметрах, снизу вверх.
    Transform Sculpt(Transform parent, string label, Material finish, bool folds,
        params (int height, int width, int depth, int forward)[] sections)
    {
        const int sides = 48;
        var points = new Vector3[sides * sections.Length];
        var triangles = new int[sides * (sections.Length - 1) * 6];
        int index = 0;
        for (int row = 0; row < sections.Length; row++)
        {
            var ring = sections[row];
            for (int side = 0; side < sides; side++)
            {
                int current = row * sides + side;
                float angle = 2 * Mathf.PI * side / sides;
                float radius = folds ? 1 + .083f * Mathf.Cos(13 * angle + row * .38f) : 1;
                float x = Mathf.Sin(angle) * radius * ring.width;
                float z = Mathf.Cos(angle) * radius * ring.depth + ring.forward;
                if (label == "Face" && z > 40)
                {
                    float nose = Mathf.Clamp01(1 - Mathf.Abs(ring.height + 18) / 48f);
                    z += 22 * nose * Mathf.Clamp01(1 - Mathf.Abs(x) / 18);
                }
                points[current] = new Vector3(x, ring.height, z) * .001f;
                if (row == 0) continue;
                int next = row * sides + (side + 1) % sides;
                triangles[index++] = current - sides;
                triangles[index++] = next - sides;
                triangles[index++] = current;
                triangles[index++] = current;
                triangles[index++] = next - sides;
                triangles[index++] = next;
            }
        }
        var mesh = new Mesh { name = label, vertices = points, triangles = triangles };
        mesh.RecalculateNormals();
        meshes.Add(mesh);
        var part = new GameObject(label);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = finish;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        return part.transform;
    }
}
