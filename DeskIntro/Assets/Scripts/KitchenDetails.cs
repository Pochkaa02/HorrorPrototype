using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    // Один меш содержит отделку нескольких рядов шкафов, объединённую по материалу.
    void ShiftCabinetTrim(MeshFilter filter, Bounds movingRun, Vector3 offset)
    {
        var mesh = Instantiate(filter.sharedMesh);
        var vertices = mesh.vertices;
        var localOffset = filter.transform.InverseTransformVector(offset);
        for (int i = 0; i < vertices.Length; i++)
            if (movingRun.Contains(filter.transform.TransformPoint(vertices[i])))
                vertices[i] += localOffset;

        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        filter.sharedMesh = mesh;
        meshes.Add(mesh);
    }

    void BuildKitchenDetails(Transform kitchen)
    {
        var details = Instantiate(Resources.Load<GameObject>(KitchenSetFolder + "Details"), root.transform, false).transform;
        details.name = "Kitchen everyday props";
        ApplyKitchenMaterials(details, "Details");

        FitPrint("Small picture over West kitchen wall", Vector3.right, 3.09f);
        FitPrint("Old kitchen picture", Vector3.right, 3.09f);
        FitPrint("Faded picture by the dining windows", Vector3.back, -5.86f);

        // Две секции у западной стены освобождают место около мойки.
        CopyModule("Kitchen base cabinet south", 1.21f);
        CopyModule("South kitchen counter", 1.21f);
        CopyModule("Kitchen base cabinet north", 1.81f);
        CopyModule("North kitchen counter", 1.81f);
        // Рабочая поверхность под часами заканчивается перед плитой.
        AlongWall("Kitchen base cabinet south", 5.24f);
        AlongWall("South kitchen counter", 5.24f);
        var endCabinet = AlongWall("Kitchen base cabinet north", 5.84f);
        var endCounter = AlongWall("North kitchen counter", 5.84f);
        OnCounter("Worn wooden cutting board", 5.81f, -.44f, 81);
        OnCounter("Dining table pitcher", 5.49f, -.62f, 26);
        OnCounter("Large kitchen tin", 5.13f, -.64f, 5);
        OnCounter("Small kitchen tin", 5.26f, -.58f, -12);
        OnCounter("Dining table teacup", 5.37f, -.37f, -38);
        OnCounter("Folded fabric inside the moving box", 5.06f, -.35f, 9);
        OnCounter("Worn book on the sideboard", 3.35f, 1.49f, 12);
        OnCounter("Small paper carton", 3.30f, 1.96f, 82);
        Place("Radio", 3.44f, 1.029f, 1.18f, 77);
        Place("BreadBox", 3.47f, 1.029f, 1.79f, 90);
        Place("WallPhone", 3.104f, 1.51f, 2.45f, 90);
        Place("Outlet", 3.104f, 1.21f, 1.53f, 90);
        Place("Switch", 3.104f, 1.23f, 2.65f, 90);
        Place("Calendar", 5.04f, 1.57f, -.794f, 0);
        Place("WallClock", 5.73f, 2.02f, -.794f, 0);
        Place("PotHolders", 6.22f, 1.55f, -.794f, 0);
        Place("ShoppingList", 3.715f, 1.48f, -.19f, 90);
        Place("DrawingHome", 3.715f, 1.075f, -.277f, 90);
        Place("TeaPot", 4.91f, .839f, 5.045f, 154);
        Place("SinkSet", 6.69f, 1.03f, 1.64f, 0);
        Place("DishLiquid", 6.787f, 1.03f, 1.064f, -90);
        // Эти предметы входят в новую модель вместе с полками и отделкой.
        details.Find("PropRunner").gameObject.SetActive(false);
        kitchen.Find("Kitchen towel over cabinet front").gameObject.SetActive(false);
        kitchen.Find("Milk glass dining pendant").gameObject.SetActive(false);
        var joinery = Instantiate(Resources.Load<GameObject>(KitchenSetFolder + "Joinery"), kitchen, false);
        ApplyKitchenMaterials(joinery.transform, "Joinery");
        // Сдвигаем нижний ряд вдоль стены вместе с техникой и утварью.
        var lowerRunOffset = Vector3.forward * .12f;
        string[] lowerRun =
        {
            "Kitchen base cabinet south", "Kitchen sink cabinet", "Kitchen base cabinet north",
            "South kitchen counter", "Counter with sink cutout", "North kitchen counter",
            "Chrome sink faucet", "Stainless steel sink", "Sink drain plug", "Mug left in the sink",
            "Draining rack", "First plate in the rack", "Second plate in the rack",
            "Used drinking glass", "Second drinking glass", "Ceramic utensil holder",
            "Timber utensil 1", "Timber utensil 2", "Timber utensil 3",
            "Worn wooden cutting board", "Spoon on the cutting board", "Small paper carton",
            "Vintage electric stove", "Blue enamel saucepan", "Old metal kettle"
        };
        var movingRun = kitchen.Find("Counter with sink cutout").GetComponent<MeshRenderer>().bounds;
        movingRun.Encapsulate(kitchen.Find("Kitchen base cabinet south").GetComponent<MeshRenderer>().bounds);
        movingRun.Encapsulate(kitchen.Find("Kitchen base cabinet north").GetComponent<MeshRenderer>().bounds);
        // Небольшой запас под ручки, выступающие за корпус.
        movingRun.Expand(.08f);
        foreach (var name in lowerRun)
            kitchen.Find(name).position += lowerRunOffset;

        details.Find("PropSinkSet").position += lowerRunOffset;
        details.Find("PropDishLiquid").position += lowerRunOffset;
        foreach (Transform piece in joinery.transform)
        {
            if (piece.name.StartsWith("CedarPlus Joinery ", System.StringComparison.Ordinal))
                ShiftCabinetTrim(piece.GetComponent<MeshFilter>(), movingRun, lowerRunOffset);
            else if (piece.name.StartsWith("CedarPlus Range ", System.StringComparison.Ordinal)
                || piece.name.StartsWith("CedarPlus Sink ", System.StringComparison.Ordinal)
                || piece.name.StartsWith("CedarPlus Enamel kettle ", System.StringComparison.Ordinal)
                || piece.name.StartsWith("CedarPlus Tea towel ", System.StringComparison.Ordinal))
                piece.position += lowerRunOffset;
        }

        var stove = kitchen.Find("Vintage electric stove").GetComponent<MeshRenderer>().bounds;
        FillCorner(endCabinet, stove, "Corner base cabinet");
        FillCorner(endCounter, stove, "Corner countertop");
        foreach (var renderer in joinery.GetComponentsInChildren<MeshRenderer>())
            if (renderer.name.StartsWith("CedarPlus Pleated glass pendant", System.StringComparison.Ordinal))
                renderer.shadowCastingMode = ShadowCastingMode.Off;

        Place("PedalBin", 3.38f, .13f, 2.31f, 90);
        var bin = details.Find("PropPedalBin");
        var binBounds = bin.GetComponent<MeshFilter>().sharedMesh.bounds;
        var blocker = bin.gameObject.AddComponent<BoxCollider>();
        blocker.center = binBounds.center;
        blocker.size = binBounds.size;

        SurfaceMark("WaterMarks", new Vector3(6.308f, 1.0304f, 1.66f) + lowerRunOffset, .17f, .14f);
        SurfaceMark("WaterMarks", new Vector3(6.283f, 1.0304f, .909f) + lowerRunOffset, .14f, .15f);
        SurfaceMark("Scuffs", new Vector3(4.94f, .1305f, 1.85f), .5f, .81f);
        SurfaceMark("Scuffs", new Vector3(4.12f, .1305f, -.33f), .62f, .74f);
        SurfaceMark("Scuffs", new Vector3(3.62f, 1.0305f, 1.46f), .31f, .38f);

        Audio.KitchenLoop(details, "ClockTick", new Vector3(5.73f, 2.02f, -.74f), .16f, 4.4f);
        Audio.KitchenLoop(details, "Compressor", new Vector3(3.68f, .47f, -.29f), .075f, 3.8f);
        Audio.KitchenLoop(details, "SinkDrops", new Vector3(6.52f, 1f, 1.30f) + lowerRunOffset, .24f, 4.8f);

        void Place(string model, float x, float y, float z, float yaw)
        {
            var item = details.Find("Prop" + model);
            item.position = new Vector3(x, y, z);
            item.rotation = Quaternion.Euler(0, yaw, 0) * item.rotation;
        }

        void FitPrint(string name, Vector3 normal, float wall)
        {
            var item = kitchen.Find(name);
            var frame = item.GetComponent<MeshRenderer>();
            var axis = item.InverseTransformDirection(normal);
            int depth = Mathf.Abs(axis.x) > .9f ? 0 : Mathf.Abs(axis.y) > .9f ? 1 : 2;
            Vector3 size = item.localScale;
            size[depth] *= .015f / Mathf.Abs(Vector3.Dot(frame.bounds.size, normal));
            item.localScale = size;
            item.position += normal * (wall + .0075f - Vector3.Dot(frame.bounds.center, normal));
        }

        Transform AlongWall(string model, float x)
        {
            var copy = Instantiate(kitchen.Find(model), details, false);
            copy.name = "South wall " + model;
            var bounds = copy.GetComponent<MeshRenderer>().bounds;
            copy.RotateAround(bounds.center, Vector3.up, 90);
            copy.position += new Vector3(x, bounds.center.y, -.79f + bounds.extents.x) - bounds.center;
            return copy;
        }

        void FillCorner(Transform endModule, Bounds stove, string name)
        {
            const float stoveClearance = .025f;
            var bounds = endModule.GetComponent<MeshRenderer>().bounds;
            float left = bounds.max.x;
            float right = stove.max.x;
            float back = bounds.min.z;
            float front = Mathf.Min(bounds.max.z, stove.min.z - stoveClearance);
            if (right <= left || front <= back)
                return;

            var corner = new GameObject(name).transform;
            corner.SetParent(details, false);
            corner.SetPositionAndRotation(bounds.center, Quaternion.identity);
            Instantiate(endModule, corner, true);
            corner.localScale = new Vector3(
                (right - left) / bounds.size.x, 1f, (front - back) / bounds.size.z);
            corner.position = new Vector3((left + right) * .5f, bounds.center.y, (back + front) * .5f);
        }

        void OnCounter(string model, float x, float z, float yaw)
        {
            var copy = Instantiate(kitchen.Find(model), details, false);
            copy.name = "Countertop " + model;
            var bounds = copy.GetComponent<MeshRenderer>().bounds;
            copy.RotateAround(bounds.center, Vector3.up, yaw);
            copy.position += new Vector3(x, 1.029f + bounds.extents.y, z) - bounds.center;
        }

        void CopyModule(string model, float z)
        {
            var original = kitchen.Find(model);
            var copy = Instantiate(original, kitchen, false);
            copy.name = "West " + model;
            var bounds = copy.GetComponent<MeshRenderer>().bounds;
            copy.RotateAround(bounds.center, Vector3.up, 180);
            copy.position += new Vector3(3.12f + bounds.extents.x, bounds.center.y, z) - bounds.center;
        }

        void SurfaceMark(string texture, Vector3 position, float width, float depth)
        {
            var mark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mark.name = texture;
            mark.GetComponent<Collider>().enabled = false;
            mark.transform.SetParent(details, false);
            mark.transform.SetPositionAndRotation(position, Quaternion.Euler(90, 0, 0));
            mark.transform.localScale = new Vector3(width, depth, 1);
            var finish = Surface(texture, Color.white);
            finish.SetFloat("_Mode", 2);
            finish.SetOverrideTag("RenderType", "Transparent");
            finish.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            finish.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            finish.SetInt("_ZWrite", 0);
            finish.EnableKeyword("_ALPHABLEND_ON");
            finish.renderQueue = (int)RenderQueue.Transparent;
            finish.mainTexture = Resources.Load<Texture2D>(KitchenSetFolder + texture);
            var renderer = mark.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
