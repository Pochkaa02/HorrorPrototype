using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public sealed partial class HouseCleaningMission
{
    GUIStyle small, body, title, hint, button;
    string caption, saveNotice;
    float captionUntil, saveNoticeUntil;
    public void Caption(string text, float seconds)
    {
        caption = text;
        captionUntil = Time.unscaledTime + seconds;
    }

    Material Surface(string name, Color color, string shader = "Standard")
    {
        var m = new Material(Shader.Find(shader))
        {name = name, color = color};
        if (m.HasProperty("_Glossiness"))
            m.SetFloat("_Glossiness", .08f);
        materials.Add(m);
        return m;
    }

    HouseCleaningTarget AddTarget(string name, HouseCleaningKind kind, Vector3 position, Vector3 size, string id, bool trigger = true)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(root.transform, false);
        obj.transform.position = position;
        var c = obj.AddComponent<BoxCollider>();
        c.size = size;
        c.isTrigger = trigger;
        var t = obj.AddComponent<HouseCleaningTarget>();
        t.Kind = kind;
        t.Id = id;
        targets.Add(t);
        return t;
    }

    void Cylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = position;
        p.transform.localScale = scale;
        p.GetComponent<Renderer>().sharedMaterial = material;
        var c = p.GetComponent<Collider>();
        c.enabled = false;
        Destroy(c);
    }

    void BuildProps()
    {
        Tool(HouseCleaningKind.Broom, new Vector3(1.72f, 0f, 1.30f));
        Tool(HouseCleaningKind.Mop, new Vector3(1.21f, 0f, 1.34f));
        AddTarget("Место для инструментов", HouseCleaningKind.ToolRack, new Vector3(1.465f, 1, 1.32f), new Vector3(.9f, 1.4f, .25f), "tool-rack");
        DownloadedHouseModels.Place("HallCeilingLamp", "Utility room ceiling fixture", root.transform, new Vector3(1.3f, 2.68f, 1.8f), new Vector3(.34f, .20f, .34f));
        var utilityLight = new GameObject("Utility room light").AddComponent<Light>();
        utilityLight.transform.SetParent(root.transform, false);
        utilityLight.transform.position = new Vector3(1.3f, 2.42f, 1.8f);
        utilityLight.color = new Color(1, .83f, .63f);
        utilityLight.intensity = 1.2f;
        utilityLight.range = 3.5f;
        utilityLight.shadows = LightShadows.Soft;
    }

    void Tool(HouseCleaningKind kind, Vector3 position)
    {
        position.y = FloorY(position) - .003f;
        var t = AddTarget(kind == HouseCleaningKind.Broom ? "Веник" : "Швабра", kind, position + Vector3.up * .65f, new Vector3(.32f, 1.4f, .32f), kind == HouseCleaningKind.Broom ? "broom" : "mop");
        bool isMop = kind == HouseCleaningKind.Mop;
        string modelName = isMop ? "CottonMop" : "SorghumBroom";
        var prefab = Resources.Load<GameObject>("CleaningTools/" + modelName);
        var model = Instantiate(prefab, t.transform);
        var renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = BoundsOf(renderers);
        model.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (var renderer in renderers)
        {
            if (isMop && renderer.name.Contains("Painted ash handle"))
            {
                var paint = Surface("Worn blue mop handle", Color.white);
                paint.mainTexture = Resources.Load<Texture2D>("CleaningTools/MopHandleWear");
                renderer.sharedMaterial = paint;
            }
            if (isMop && renderer.name.Contains("Twisted looped cotton yarn"))
            {
                // Pivot at floor level, so compression keeps the cotton in contact.
                var yarn = new GameObject("Mop yarn flex").transform;
                yarn.SetParent(t.transform, false);
                yarn.position = position;
                renderer.transform.SetParent(yarn, true);
            }
        }

        // Rotate around the bristles so the handle leans against the pantry wall.
        float wallFace = 1.018f;
        float lean = Mathf.Asin(Mathf.Clamp01((position.z - wallFace - .015f) / bounds.size.y)) * Mathf.Rad2Deg;
        t.transform.RotateAround(position, Vector3.right, -lean);
        float floorCorrection = position.y - BoundsOf(renderers).min.y;
        t.transform.position += Vector3.up * floorCorrection;
    }

    float FloorY(Vector3 p)
    {
        float y = .075f;
        foreach (var hit in Physics.RaycastAll(new Vector3(p.x, .5f, p.z), Vector3.down, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (hit.collider.GetComponentInParent<DeskFreeWalk>() == null)
                y = Mathf.Max(y, hit.point.y);
        return y + .003f;
    }

    void BuildCleaning()
    {
        Physics.SyncTransforms();
        Vector3[] positions = {new Vector3(-.8f, 0, -3.5f), new Vector3(-1.1f, 0, -.8f), new Vector3(-3.07f, 0, -3.69f), new Vector3(-5.8f, 0, -1.4f), new Vector3(-3.81f, 0, 1.28f), new Vector3(-3.09f, 0, 4.32f), new Vector3(-1.1f, 0, 5.1f), new Vector3(1.5f, 0, 3.65f), new Vector3(1.8f, 0, 1.35f), new Vector3(1.8f, 0, 0), new Vector3(4.49f, 0, .53f), new Vector3(5.6f, 0, 3.31f), new Vector3(5f, 0, -3.8f)};
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 paperPosition = positions[i];
            if (i == 8)
                paperPosition.x = .80f;
            if (i == 6 || i == 9)
                paperPosition.z -= .21f;
            // Бумага в прачечной лежит перед коробками, а не под ними.
            if (i == 3)
                paperPosition.z += .5f;
            if (i == 5)
                paperPosition.x += .09f;
            Paper(paperPosition, i);
            Vector3 dustPosition = positions[i] + new Vector3(.35f, 0, .4f);
            // Перед сантехникой оставляем место для насадки швабры.
            if (i == 9)
                dustPosition = new Vector3(1.86f, 0, -.43f);
            if (i == 6)
                dustPosition = new Vector3(-.79f, 0, 4.79f);
            Dirt(dustPosition, "dust-" + i, false);
            // Оставляем мусор перед стиральной машиной, в пределах досягаемости метлы.
            var debrisOffset = i == 3 ? new Vector3(-.02f, 0, -.18f) : new Vector3(-.45f, 0, .25f);
            if (i == 6)
                debrisOffset = new Vector3(-.082f, 0, -.56f);
            Debris(positions[i] + debrisOffset, i);
        }

        TotalRubbish = positions.Length;
        TotalDebris = positions.Length;
        TotalDust = positions.Length;
    }

    void Paper(Vector3 p, int i)
    {
        p.y = FloorY(p) + .015f;
        var t = AddTarget("Смятая бумага", HouseCleaningKind.Rubbish, p, new Vector3(.24f, .16f, .24f), "paper-" + i);
        var prefab = Resources.Load<GameObject>("CleaningDirt/DiscardedLetter");
        if (prefab != null)
        {
            var model = Instantiate(prefab, t.transform);
            var rs = model.GetComponentsInChildren<Renderer>();
            var b = BoundsOf(rs);
            model.transform.localScale *= .19f / Mathf.Max(.01f, b.size.magnitude);
            b = BoundsOf(rs);
            model.transform.position += p - new Vector3(b.center.x, b.min.y, b.center.z);
            model.transform.Rotate(0, i * 47, 0, Space.World);
        }
    }

    static Bounds BoundsOf(Renderer[] rs)
    {
        var b = rs[0].bounds;
        foreach (var r in rs)
            b.Encapsulate(r.bounds);
        return b;
    }

    void Debris(Vector3 p, int index)
    {
        p.y = FloorY(p);
        var t = AddTarget("Сухой мусор", HouseCleaningKind.Debris, p, new Vector3(.43f, .065f, .4f), "debris-" + index);
        var prefab = Resources.Load<GameObject>("CleaningDirt/DryFloorDebris");
        var model = Instantiate(prefab, t.transform, false);
        model.transform.localRotation = Quaternion.Euler(0, index * 57, 0);
        model.transform.localScale = Vector3.one * (.88f + (index % 4) * .07f);
        t.gameObject.AddComponent<DebrisSweep>().Initialize(model.GetComponentsInChildren<Renderer>());
    }

    void Dirt(Vector3 p, string id, bool wet)
    {
        p.y = FloorY(p);
        var t = AddTarget(wet ? "Мокрые следы" : "Пыль и грязь", HouseCleaningKind.Dust, p, new Vector3(.6f, .06f, .56f), id);
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        int shapes = wet ? 4 : 1;
        for (int shape = 0; shape < shapes; shape++)
        {
            var center = wet ? new Vector3(shape < 2 ? -.10f : .10f, 0, (shape % 2) * .18f - .09f) : Vector3.zero;
            int start = vertices.Count;
            vertices.Add(center);
            uv.Add(Vector2.one * .5f);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2 / 24;
                float radius = wet ? .065f : .28f + Mathf.Sin(i * 3.1f + id.Length) * .025f;
                var point = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius * (wet ? 1.4f : 1));
                vertices.Add(center + point);
                uv.Add(new Vector2(Mathf.Cos(angle) * .5f + .5f, Mathf.Sin(angle) * .5f + .5f));
                triangles.Add(start);
                triangles.Add(start + (i + 1) % 24 + 1);
                triangles.Add(start + i + 1);
            }
        }

        var mesh = new Mesh{name = wet ? "Wet sole prints" : "Soft edged dirt"};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        meshes.Add(mesh);
        var material = Surface(wet ? "Damp footprints" : "Fine floor dust", wet ? new Color(.11f, .13f, .14f, .85f) : new Color(.28f, .23f, .16f, .88f), "Desk Intro/Episode Dirt");
        material.SetFloat("_Wet", wet ? 1 : 0);
        if (!wet)
        {
            // The ID is stable across save/load, so each spot keeps its texture.
            int variant = int.Parse(id.Substring("dust-".Length)) % 3 + 1;
            material.mainTexture = Resources.Load<Texture2D>("CleaningDirt/Stain-" + variant);
        }
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    public void AddWetFootprints()
    {
        if (targets.Any(t => t.Id == "trace-0"))
            return;
        for (int i = 0; i < 3; i++)
            Dirt(new Vector3(-.18f + i * .08f, 0, -3.95f + i * .36f), "trace-" + i, true);
        TotalDust += 3;
        Physics.SyncTransforms();
    }

    GameObject ClutterBlock(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid)
        {
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }

        return obj;
    }

    public string Objective
    {
        get
        {
            if (Ended)
                return "Вступление завершено";
            if (Director != null && Director.EndingStarted)
                return "Прислушайтесь…";
            if (!DoorUnlocked)
                return "Открыть мамин дом";
            if (!cellarUnlocked && cellarKeyTaken) return "Отпереть дверь подвала";
            if (!cellarKeyTaken && cellarDoorTried) return "Поискать ключ среди писем в столовой";
            if (!boxExamined && !HasBroom && !HasMop)
                return transform.position.y < -1 ? "Осмотреть шкатулку" : "Осмотреть дом и спуститься в подвал";
            if (!HasBroom || !HasMop)
                return "Найти веник и швабру в подсобке";
            if (CleaningComplete && Director.EventMask == 31)
                return "Вернуть инструменты в подсобку";
            if (CleaningComplete)
                return "Осмотрите прихожую. В доме что-то слышно.";
            return "Подготовить дом к продаже";
        }
    }

    string Hint()
    {
        if (hovered == null || hovered.Collected)
            return "";
        switch (hovered.Kind)
        {
            case HouseCleaningKind.Door:
                return DoorUnlocked ? "E  ·  " + (FrontDoor.Open ? "закрыть дверь" : "открыть дверь") : StoryInventory.Instance != null && StoryInventory.Instance.HasHouseKeys ? "E  ·  открыть ключом" : "Нужен ключ от дома";
            case HouseCleaningKind.UtilityDoor:
                return "E  ·  " + (interiorDoors[hovered].Open ? "закрыть дверь" : "открыть дверь");
            case HouseCleaningKind.Broom:
                return "E  ·  взять веник";
            case HouseCleaningKind.Mop:
                return "E  ·  взять швабру";
            case HouseCleaningKind.CellarDoor:
                return cellarDoor.Open ? "E  ·  закрыть дверь" : cellarKeyTaken ? "E  ·  открыть подвал" : "E  ·  проверить дверь";
            case HouseCleaningKind.CellarMail:
                return "E  ·  сдвинуть письма";
            case HouseCleaningKind.CellarKey:
                return "E  ·  взять ключ от подвала";
            case HouseCleaningKind.MusicBox:
                return "E  ·  осмотреть шкатулку";
            case HouseCleaningKind.Note:
                return "E  ·  прочитать записку";
            case HouseCleaningKind.ToolRack:
                return CleaningComplete && Director.EventMask == 31 ? "E  ·  поставить инструменты на место" : "";
            default:
                return !HasBroom || !HasMop ? "Сначала найдите инструменты" : hovered.Kind == HouseCleaningKind.Rubbish ? "E  ·  подобрать бумагу" : hovered.Kind == HouseCleaningKind.Debris ? "Удерживайте E  ·  подмести" : "Удерживайте E  ·  оттереть пятно";
        }
    }

    void Styles()
    {
        if (body != null)
            return;
        var font = Resources.Load<Font>("ObjectiveFont");
        body = new GUIStyle(GUI.skin.label)
        {font = font, fontSize = 20, wordWrap = true, normal = {textColor = new Color(.9f, .88f, .81f)}};
        small = new GUIStyle(body)
        {fontSize = 14};
        title = new GUIStyle(body)
        {fontSize = 29};
        hint = new GUIStyle(body)
        {alignment = TextAnchor.MiddleCenter};
        button = new GUIStyle(GUI.skin.button)
        {font = font, fontSize = 18, fixedHeight = 45};
    }

    void Box(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    void OnGUI()
    {
        if (!initialized)
            return;
        Styles();
        var previous = GUI.matrix;
        float scale = Screen.height / 900f;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (!Ended)
        {
            Box(new Rect(26, 25, 500, 112), new Color(.025f, .025f, .022f, .78f));
            GUI.Label(new Rect(42, 36, 470, 25), "ДОМ МАТЕРИ  /  ВЕЧЕР", small);
            GUI.Label(new Rect(42, 62, 470, 35), Objective, body);
            string counters = HasBroom && HasMop ? $"Бумага {CleanedRubbish}/{TotalRubbish}    Сор {CleanedDebris}/{TotalDebris}    Пятна {CleanedDust}/{TotalDust}" : $"Веник: {(HasBroom ? "взят" : "—")}    Швабра: {(HasMop ? "взята" : "—")}";
            if (boxExamined || HasBroom || HasMop) GUI.Label(new Rect(42, 103, 470, 28), counters, small);
            if (!Paused && !ReadingNote && !Director.EndingStarted)
            {
                Box(new Rect(width / 2 - 2, 448, 4, 4), hovered != null ? new Color(.9f, .78f, .5f, .9f) : new Color(1, 1, 1, .5f));
                string text = Hint();
                if (!string.IsNullOrEmpty(text))
                {
                    Box(new Rect(width / 2 - 260, 505, 520, 42), new Color(.025f, .025f, .02f, .75f));
                    GUI.Label(new Rect(width / 2 - 250, 510, 500, 32), text, hint);
                }

                if (IsWorking)
                {
                    Box(new Rect(width / 2 - 100, 487, 200, 3), new Color(1, 1, 1, .15f));
                    Box(new Rect(width / 2 - 100, 487, 200 * Progress, 3), new Color(.85f, .76f, .53f, 1));
                }
            }

            if (Time.unscaledTime < captionUntil)
                GUI.Label(new Rect(width / 2 - 430, 790, 860, 65), caption, hint);
            if (Time.unscaledTime < saveNoticeUntil)
                GUI.Label(new Rect(width - 230, 860, 200, 25), saveNotice, small);
        }

        if (ReadingNote && reading.Kind == HouseCleaningKind.MusicBox)
        {
            Box(new Rect(width / 2 - 360, 676, 720, 174), new Color(.04f,.035f,.03f,.87f));
            GUI.Label(new Rect(width / 2 - 335, 689, 670, 26), "МУЗЫКАЛЬНАЯ ШКАТУЛКА", small);
            GUI.Label(new Rect(width / 2 - 335, 724, 670, 85), reading.Description, body);
            GUI.Label(new Rect(width / 2 - 335, 818, 670, 26), "E / ESC  ·  закончить осмотр", small);
        }
        else if (ReadingNote)
        {
            Box(new Rect(0, 0, width, 900), new Color(0, 0, 0, .8f));
            Box(new Rect(width / 2 - 300, 150, 600, 580), new Color(.16f, .15f, .12f, .98f));
            GUI.Label(new Rect(width / 2 - 260, 185, 520, 48), "ЗАПИСКА", title);
            GUI.Label(new Rect(width / 2 - 260, 255, 520, 380), reading.Description, body);
            GUI.Label(new Rect(width / 2 - 260, 666, 520, 36), "E / ESC  ·  закончить осмотр", small);
        }

        if (Paused)
        {
            Box(new Rect(0, 0, width, 900), new Color(.01f, .012f, .014f, .92f));
            GUI.Label(new Rect(width / 2 - 170, 250, 400, 60), "ПАУЗА", title);
            if (GUI.Button(new Rect(width / 2 - 170, 355, 340, 45), "Продолжить", button))
                SetPaused(false);
            if (GUI.Button(new Rect(width / 2 - 170, 415, 340, 45), "Сохранить", button))
                SaveNow();
            if (GUI.Button(new Rect(width / 2 - 170, 475, 340, 45), "Сохранить и выйти", button))
            {
                if (SaveNow())
                {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
            }

            GUI.Label(new Rect(width / 2 - 170, 550, 400, 90), "WASD — ходьба · Shift — бег\nE — взаимодействие · Esc — пауза", small);
        }

        float black = Ended ? 1 : Director.Blackout;
        if (black > 0)
            Box(new Rect(0, 0, width, 900), new Color(0, 0, 0, black));
        if (Ended)
        {
            GUI.Label(new Rect(width / 2 - 240, 350, 520, 70), "Кто-то вошёл в дом.", title);
            GUI.Label(new Rect(width / 2 - 240, 425, 520, 40), "КОНЕЦ ВСТУПЛЕНИЯ", small);
            if (GUI.Button(new Rect(width / 2 - 170, 540, 340, 45), "Новая игра", button))
                EpisodeEntryMenu.Restart();
        }

        GUI.matrix = previous;
    }
}
