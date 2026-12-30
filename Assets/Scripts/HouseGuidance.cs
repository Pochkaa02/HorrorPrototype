using UnityEngine;

public sealed partial class HouseCleaningMission
{
    GUIStyle guidanceLabel;

    // Возвращает именно цель действия. Повороты лестницы и двери нужны только указателю.
    public HouseCleaningTarget GuidanceTarget()
    {
        if (!initialized || Ended)
            return null;
        if (!DoorUnlocked)
            return ActiveTarget(HouseCleaningKind.Door);
        if (!MirrorSeen)
            return ActiveTarget(HouseCleaningKind.Mirror);
        if (!boxExamined || (DiaryRead && !BoxWound))
        {
            if (cellarMailMoved && !cellarKeyTaken)
                return cellarKey;
            if (!cellarKeyTaken && cellarDoorTried)
                return cellarMail;
            if (!cellarUnlocked)
                return ActiveTarget(HouseCleaningKind.CellarDoor);
            return ActiveTarget(HouseCleaningKind.MusicBox);
        }
        if (!DiaryRead)
            return ActiveTarget(HouseCleaningKind.Diary);
        if (ToolsReturned)
            return ActiveTarget(HouseCleaningKind.Mirror);
        if (!HasBroom)
            return ActiveTarget(HouseCleaningKind.Broom);
        if (!HasMop)
            return ActiveTarget(HouseCleaningKind.Mop);
        if (CleaningComplete)
            return Director.EventMask == 31 ? ActiveTarget(HouseCleaningKind.ToolRack) : null;

        foreach (var trace in targets)
            if (!trace.Collected && trace.Id.StartsWith("trace-", System.StringComparison.Ordinal))
                return trace;
        HouseCleaningTarget nearest = null;
        float best = float.MaxValue;
        foreach (var t in targets)
        {
            if (!IsDirt(t) || t.Collected || !t.gameObject.activeInHierarchy)
                continue;
            Vector3 point = t.transform.position;
            float cost = Vector3.Distance(view.transform.position, point);
            if (cost >= best)
                continue;
            // Сначала заканчиваем уборку поблизости, даже если пятно за стеной ближе.
            if (Physics.Linecast(view.transform.position, point + Vector3.up * .05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                cost += 5;
            if (cost < best)
            {
                best = cost;
                nearest = t;
            }
        }
        return nearest;
    }

    HouseCleaningTarget ActiveTarget(HouseCleaningKind kind)
    {
        foreach (var t in targets)
            if (t.Kind == kind && !t.Collected && t.gameObject.activeInHierarchy)
                return t;
        return null;
    }

    // Через холл можно пройти во все комнаты. Исключения — прачечная за спальней
    // и кабинет за кухней. Координаты проходов соответствуют плану HouseBlockout.
    enum Area { Hall, Porch, West, Living, Bedroom, Laundry, Guest, Bath, Pantry, Stairs, East, Office }

    static Area RoomAt(Vector3 p)
    {
        if (p.y < -.15f || (p.x > 0 && p.x < 3.2f && p.z > 4.2f)) return Area.Stairs;
        if (p.z < -4.5f && p.x > -2 && p.x < 3) return Area.Porch;
        if (p.z < -6 || p.z > 6 || Mathf.Abs(p.x) > 7) return Area.Porch;
        if (p.x < -2)
        {
            if (p.z > .2f) return Area.Living;
            if (p.z < -2.2f) return Area.Bedroom;
            return p.x < -4 ? Area.Laundry : Area.West;
        }
        if (p.z > 4.2f && p.x < 0) return Area.Guest;
        if (p.x > 3) return p.z < -.9f ? Area.Office : Area.East;
        if (p.x > 0 && p.z > -.9f && p.z < 2.8f) return p.z < .9f ? Area.Bath : Area.Pantry;
        return Area.Hall;
    }

    static Area ParentRoom(Area room)
    {
        if (room == Area.Laundry) return Area.Bedroom;
        if (room == Area.Living || room == Area.Bedroom) return Area.West;
        if (room == Area.Office) return Area.East;
        return Area.Hall;
    }

    static Area NextPassage(Area from, Area to)
    {
        // Если цель глубже в том же крыле, идти внутрь. Иначе выйти в соседний зал.
        for (Area room = to; room != Area.Hall; room = ParentRoom(room))
            if (ParentRoom(room) == from)
                return room;
        return from;
    }

    static Vector3 PassagePoint(Area room) => room switch
    {
        Area.Porch => new Vector3(-.9f, 1.12f, -4.5f),
        Area.West => new Vector3(-2, 1.16f, -1),
        Area.Living => new Vector3(-2.9f, 1.16f, .2f),
        Area.Laundry => new Vector3(-4.825f, 1.16f, -2.2f),
        Area.Bedroom => new Vector3(-2.825f, 1.16f, -2.2f),
        Area.Guest => new Vector3(-1, 1.16f, 4.2f),
        Area.Bath => new Vector3(0, 1.16f, -.2f),
        Area.Pantry => new Vector3(1.725f, 1.12f, 2.8f),
        Area.Stairs => new Vector3(1.15f, 1.16f, 4.2f),
        Area.East => new Vector3(3.2f, 1.16f, 3.56f),
        Area.Office => new Vector3(4.05f, 1.16f, -.9f),
        _ => Vector3.zero
    };

    static string RoomName(Area room) => room switch
    {
        Area.Porch => "Крыльцо",
        Area.Living => "Гостиная",
        Area.Laundry => "Прачечная",
        Area.Bedroom => "Спальня",
        Area.Guest => "Гостевой санузел",
        Area.Bath => "Ванная",
        Area.Pantry => "Подсобка",
        Area.Stairs => "Подвал",
        Area.East => "Кухня и столовая",
        Area.Office => "Кабинет",
        _ => "Холл"
    };

    // Под верхней площадкой идёт нижний марш. По одним X и Z их не различить.
    static Vector3 StairPoint(Vector3 feet, bool descending, Vector3 goal)
    {
        if (descending)
        {
            if (feet.y > -.16f && feet.z < 5.12f)
                return feet.x < 2.33f ? new Vector3(2.64f, 1, 4.58f) : new Vector3(2.64f, 1, 5.52f);
            if (feet.x > .88f && feet.z > 5.12f) return new Vector3(.57f, -.96f, 5.52f);
            if (feet.z > 2.85f) return new Vector3(.57f, -3, 2.35f);
            return goal;
        }
        if (feet.y < -1.7f && feet.z < 5.2f)
            return feet.z < 2.85f ? new Vector3(.57f, -2.95f, 3.19f) : new Vector3(.57f, -.96f, 5.52f);
        if (feet.z >= 5.05f && feet.x < 2.42f) return new Vector3(2.64f, 1, 5.52f);
        if (feet.z >= 4.94f) return new Vector3(2.64f, 1, 4.58f);
        return PassagePoint(Area.Stairs);
    }

    Vector3 GuidancePoint(HouseCleaningTarget target, out string label)
    {
        Vector3 feet = player.transform.position;
        Vector3 goal = target.transform.position;
        Area from = RoomAt(feet);
        Area to = target.Kind == HouseCleaningKind.CellarDoor ? Area.Hall : RoomAt(goal);
        label = RoomName(to) + "  /  " + target.name;
        if (target.Kind == HouseCleaningKind.Door) label = "Входная дверь";
        if (target.Kind == HouseCleaningKind.CellarDoor) label = "Дверь в подвал";
        if (from == Area.Stairs)
        {
            Vector3 point = StairPoint(feet, to == Area.Stairs, goal);
            if (point != goal) label = to == Area.Stairs ? "Вниз в подвал" : "Наверх в холл";
            return point;
        }
        if (from == to || target.Kind == HouseCleaningKind.Door)
            return goal;

        Area passage = NextPassage(from, to);
        Vector3 door = PassagePoint(passage);
        // У самого порога не уводим взгляд в пол, указываем цель по ту сторону.
        if (Vector3.Distance(feet, new Vector3(door.x, feet.y, door.z)) < .55f)
        {
            bool closed = passage == Area.Porch && !FrontDoor.Open;
            foreach (var pair in interiorDoors)
                if (!pair.Value.Open && (pair.Key.transform.position - door).sqrMagnitude < .04f)
                    closed = true;
            if (!closed)
                return passage == Area.Stairs ? new Vector3(1.15f, 1, 4.58f) : goal;
        }
        if (door != goal)
            label = (passage == from ? "Выход  /  " : "Проход  /  ") + RoomName(passage);
        return door;
    }

    void DrawGuidance(float width)
    {
        if (Event.current.type != EventType.Repaint || !Input.GetKey(KeyCode.Q) || player == null)
            return;
        var target = GuidanceTarget();
        if (target == null)
            return;

        Vector3 point = GuidancePoint(target, out string label);
        Vector3 v = view.WorldToViewportPoint(point);
        Vector2 center = new Vector2(width * .5f, 450);
        Vector2 offset = new Vector2((v.x - .5f) * width, (.5f - v.y) * 900);
        if (v.z <= .01f)
        {
            // За спиной выбираем короткую сторону разворота, независимо от наклона головы.
            float side = view.transform.InverseTransformPoint(point).x;
            offset = new Vector2(side < 0 ? -width : width, 0);
        }
        float edge = Mathf.Max(Mathf.Abs(offset.x) / (center.x - 38), Mathf.Abs(offset.y) / 378);
        Vector2 marker = center + offset / Mathf.Max(1, edge);
        Color gold = new Color(.93f, .79f, .51f);
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(edge > 1 ? Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg + 45 : 45, marker);
        Box(new Rect(marker.x - 7, marker.y - 7, 14, 3), gold);
        Box(new Rect(marker.x + 4, marker.y - 7, 3, 14), gold);
        if (edge <= 1)
        {
            Box(new Rect(marker.x - 7, marker.y + 4, 14, 3), gold);
            Box(new Rect(marker.x - 7, marker.y - 7, 3, 14), gold);
        }
        GUI.matrix = matrix;

        guidanceLabel ??= new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
        float distance = Vector3.Distance(view.transform.position, point);
        string text = $"{label}   ·   {distance:0.0} м";
        float panelWidth = Mathf.Min(width - 40, guidanceLabel.CalcSize(new GUIContent(text)).x + 36);
        float x = Mathf.Clamp(marker.x - panelWidth * .5f, 20, width - panelWidth - 20);
        float y = marker.y < 190 ? marker.y + 20 : marker.y - 54;
        Rect panel = new Rect(x, y, panelWidth, 34);
        Box(panel, new Color(.03f, .029f, .025f, .88f));
        Box(new Rect(x, y, 2, 34), gold);
        GUI.Label(panel, text, guidanceLabel);
    }
}
