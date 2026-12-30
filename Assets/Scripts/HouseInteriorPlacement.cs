#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HouseInteriorPlacement
{
    const string Library = "Assets/Art/InteriorLibrary/";
    const string Output = "Assets/Resources/HouseInterior/FurnishedRooms.prefab";
    [Serializable] sealed class Materials
    {
        public MaterialEntry[] materials;
        public MaterialBinding[] bindings;
    }
    [Serializable] sealed class MaterialBinding { public string name; public string[] materials; }
    [Serializable] sealed class MaterialEntry { public string name, albedo; }
    static GameObject staging;

    public static void InstallInPlayMode(Transform house)
    {
        try
        {
            WithLayout(root => UnityEngine.Object.Instantiate(root, house, false).name = root.name);
        }
        catch (Exception error)
        {
            Debug.LogError("Не удалось расставить интерьер дома: " + error, house);
        }
    }

    static void WithLayout(Action<GameObject> useLayout)
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            staging = new GameObject("Furnished rooms");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(staging, preview);
            Layout();
            useLayout(staging);
        }
        finally
        {
            staging = null;
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    [MenuItem("Mother House/Assets/Arrange interior models (Undo)")]
    public static void Arrange()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Интерьер дома", "Выйди из Play Mode и повтори команду.", "OK");
            return;
        }

        try
        {
            WithLayout(root =>
            {
                const string folder = "Assets/Resources/HouseInterior";
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder("Assets/Resources", "HouseInterior");

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Output, out bool saved);
                if (!saved || prefab == null) throw new IOException("Не удалось сохранить " + Output);

                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                var house = scene.GetRootGameObjects()
                    .Select(gameObject => gameObject.GetComponentInChildren<HouseBlockout>(true))
                    .FirstOrDefault(component => component != null);
                if (house != null)
                {
                    Undo.IncrementCurrentGroup();
                    int group = Undo.GetCurrentGroup();
                    Undo.SetCurrentGroupName("Расставить интерьер дома");
                    var previous = house.transform.Find(root.name);
                    var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, house.transform);
                    placed.name = root.name;
                    Undo.RegisterCreatedObjectUndo(placed, "Расставить интерьер дома");
                    if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
                    Undo.CollapseUndoOperations(group);
                    EditorSceneManager.MarkSceneDirty(scene);
                }

                string result = house != null
                    ? "Дом в открытой сцене обновлён. Доступна отмена."
                    : "Дом создаётся после заставки в Play Mode.";
                EditorUtility.DisplayDialog("Интерьер дома", $"Сохранено предметов: {root.transform.childCount}. {result}", "OK");
            });
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorUtility.DisplayDialog("Ошибка расстановки интерьера", error.Message, "OK");
        }
    }

    static void Layout()
    {
        LivingRoom();
        Bedroom();
        Office();
        KitchenAndDining();
        LaundryAndPantry();
        HallAndBathrooms();
    }

    static void LivingRoom()
    {
        Put("Furniture", "sofa_03", -4.65f, Floor, 5.28f, 180, 2.55f);
        Put("Furniture", "mid_century_lounge_chair", -6.22f, Floor, 2.05f, 55, .88f);
        Put("Furniture", "coffee_table_round_01", -4.95f, Floor, 3.78f, 0, .89f);
        Put("Furniture", "vintage_wooden_drawer_01", -2.64f, Floor, 3.38f, 270, 1.54f);
        On("Electronics", "television_02", "vintage_wooden_drawer_01", -2.62f, 3.5f, 270, .61f);
        On("Electronics", "gaming_console", "vintage_wooden_drawer_01", -2.64f, 2.91f, 270, .28f);
        On("Decor", "carved_wooden_elephant", "vintage_wooden_drawer_01", -2.64f, 3.94f, 245, .12f);
        Put("Furniture", "wooden_bookshelf_worn", -6.48f, Floor, 3.51f, 90, 1.27f);
        On("Decor", "marble_bust_01", "wooden_bookshelf_worn", -6.48f, 3.38f, 70, .21f);
        On("Decor", "ceramic_vase_01", "wooden_bookshelf_worn", -6.48f, 3.84f, 0, .14f);
        On("Decor", "mantel_clock_01", "wooden_bookshelf_worn", -6.48f, 3.04f, 90, .24f);
        Put("Furniture", "side_table_01", -2.61f, Floor, 5.22f, 270, .54f);
        On("Lighting", "vintage_oil_lamp", "side_table_01", -2.61f, 5.31f, 0, .13f);
        On("Decor", "standing_picture_frame_01", "side_table_01", -2.59f, 5.09f, 250, .14f);
        On("Kitchen", "wooden_bowl_02", "coffee_table_round_01", -5.02f, 3.93f, 0, .15f);
        On("Electronics", "portable_cassette_player", "coffee_table_round_01", -4.78f, 3.67f, 162, .17f);
        On("Clutter", "binder_notebook", "coffee_table_round_01", -5.11f, 3.61f, 18, .22f);
        Wall("Decor", "fancy_picture_frame_01", -2.09f, 1.47f, 3.38f, 270, .65f);
        Wall("Decor", "hanging_picture_frame_02", -6.86f, 1.41f, 1.1f, 90, .66f);
        Wall("Lighting", "industrial_wall_sconce", -2.09f, 1.79f, 4.82f, 270, .18f);
    }

    static void Bedroom()
    {
        Put("Furniture", "old_bed_frame", -5.13f, Floor, -4.64f, 0, 2.05f);
        Put("Furniture", "painted_wooden_nightstand", -5.97f, Floor, -5.55f, 0, .45f);
        On("Electronics", "alarm_clock_01", "painted_wooden_nightstand", -5.89f, -5.52f, 12, .16f);
        On("Decor", "standing_picture_frame_01", "painted_wooden_nightstand", -6.07f, -5.64f, 26, .12f);
        Put("Furniture", "ClassicNightstand_01", -4.28f, Floor, -5.54f, 0, .48f);
        On("Lighting", "wooden_candlestick", "ClassicNightstand_01", -4.35f, -5.63f, 0, .10f);
        On("Clutter", "binder_notebook", "ClassicNightstand_01", -4.21f, -5.47f, -17, .19f);
        Put("Furniture", "painted_wooden_cabinet", -3.16f, Floor, -5.47f, 0, 1.16f);
        On("Decor", "ceramic_vase_02", "painted_wooden_cabinet", -3.51f, -5.47f, 0, .19f);
        On("Clutter", "wicker_basket_01", "painted_wooden_cabinet", -2.94f, -5.48f, 4, .34f);
        On("Electronics", "cassette_player", "painted_wooden_cabinet", -3.22f, -5.43f, 15, .13f);
        Put("Decor", "vintage_suitcase", -6.47f, Floor, -3.43f, 90, .76f);
        Put("Furniture", "painted_wooden_stool", -6.43f, Floor, -2.62f, 10, .34f);
        On("Decor", "throw_pillows_01", "painted_wooden_stool", -6.43f, -2.62f, 6, .31f);
        Wall("Decor", "ornate_mirror_01", -6.86f, 1.15f, -3.36f, 90, .46f);
        Wall("Decor", "fancy_picture_frame_02", -2.09f, 1.46f, -3.47f, 270, .42f);
    }

    static void Office()
    {
        Put("Furniture", "metal_office_desk", 5.15f, Floor, -5.36f, 0, 1.82f);
        Put("Furniture", "SchoolChair_01", 5.15f, Floor, -4.59f, 180, .52f);
        On("Electronics", "classic_laptop", "metal_office_desk", 5.15f, -5.33f, 0, .44f);
        On("Lighting", "desk_lamp_arm_01", "metal_office_desk", 4.53f, -5.54f, 45, .35f);
        On("Clutter", "office_notepads", "metal_office_desk", 5.65f, -5.25f, 8, .39f);
        On("Clutter", "vintage_stapler", "metal_office_desk", 5.83f, -5.53f, -12, .16f);
        On("Clutter", "stationery_supplies", "metal_office_desk", 4.68f, -5.13f, 0, .22f);
        Put("Furniture", "steel_frame_shelves_01", 6.55f, Floor, -2.51f, 270, 1.16f);
        On("Clutter", "plastic_container", "steel_frame_shelves_01", 6.55f, -2.55f, 270, .38f);
        On("Clutter", "binder_notebook", "steel_frame_shelves_01", 6.55f, -2.17f, 270, .25f);
        Put("Furniture", "WoodenTable_03", 3.54f, Floor, -4.55f, 90, 1.07f);
        On("Electronics", "vintage_radio_transceiver", "WoodenTable_03", 3.54f, -4.73f, 90, .44f);
        On("Clutter", "clipboard", "WoodenTable_03", 3.54f, -4.25f, 80, .30f);
        Put("Furniture", "drawer_cabinet", 3.5f, Floor, -2.94f, 90, .81f);
        On("Clutter", "plastic_crate_01", "drawer_cabinet", 3.5f, -3.07f, 90, .28f);
        On("Clutter", "wicker_basket_02", "drawer_cabinet", 3.5f, -2.75f, 80, .25f);
        Wall("Electronics", "wall_clock", 3.09f, 1.73f, -4.56f, 90, .30f);
        Wall("Decor", "hanging_picture_frame_01", 6.86f, 1.39f, -3.25f, 270, .38f);
    }

    static void KitchenAndDining()
    {
        Put("Furniture", "dining_table", 5.08f, Floor, 4.88f, 0, 1.56f);
        Put("Furniture", "dining_chair_02", 4.65f, Floor, 4.15f, 0, .45f);
        Put("Furniture", "dining_chair_02", 5.49f, Floor, 4.15f, 0, .45f);
        Put("Furniture", "dining_chair_02", 3.99f, Floor, 4.92f, 90, .45f);
        Put("Furniture", "dining_chair_02", 6.16f, Floor, 4.92f, 270, .45f);
        On("Kitchen", "tea_set_01", "dining_table", 4.77f, 4.94f, 10, .52f);
        On("Kitchen", "jug_01", "dining_table", 5.23f, 5.05f, -25, .23f);
        On("Kitchen", "wooden_bowl_01", "dining_table", 5.49f, 4.73f, 0, .26f);
        On("Lighting", "brass_candleholders", "dining_table", 5.54f, 5.16f, 0, .31f);
        Put("Furniture", "painted_wooden_table", 6.46f, Tile, .78f, 270, 1.58f);
        On("Electronics", "vintage_microwave", "painted_wooden_table", 6.52f, .37f, 270, .49f);
        On("Kitchen", "wooden_cutting_board", "painted_wooden_table", 6.42f, .81f, 265, .30f);
        On("Kitchen", "wooden_spoon", "wooden_cutting_board", 6.42f, .81f, 5, .20f);
        On("Electronics", "vintage_electric_kettle", "painted_wooden_table", 6.53f, 1.28f, 245, .26f);
        Put("Electronics", "electric_stove", 6.49f, Tile, -.53f, 270, .62f);
        On("Kitchen", "pot_enamel_01", "electric_stove", 6.40f, -.67f, 20, .20f);
        On("Kitchen", "brass_pan_01", "electric_stove", 6.46f, -.38f, 265, .29f);
        Put("Furniture", "modern_wooden_cabinet", 3.48f, Tile, 1.76f, 90, 1.27f);
        On("Kitchen", "wine_bottles_01", "modern_wooden_cabinet", 3.46f, 1.38f, 90, .39f);
        On("Kitchen", "ceramic_pot", "modern_wooden_cabinet", 3.48f, 1.81f, 8, .24f);
        On("Kitchen", "brass_pot_01", "modern_wooden_cabinet", 3.48f, 2.19f, 32, .21f);
        Wall("Electronics", "wall_clock", 3.09f, 1.8f, 1.91f, 90, .32f);
        Wall("Decor", "hanging_picture_frame_02", 3.29f, 1.38f, 5.24f, 90, .55f);
    }

    static void LaundryAndPantry()
    {
        Put("Furniture", "painted_wooden_shelves", -6.5f, Tile, -.58f, 90, .87f);
        On("Clutter", "all_purpose_cleaner", "painted_wooden_shelves", -6.5f, -.77f, 80, .13f);
        On("Clutter", "bleach_bottle", "painted_wooden_shelves", -6.5f, -.54f, 92, .10f);
        On("Clutter", "medical_box", "painted_wooden_shelves", -6.5f, -.30f, 90, .22f);
        Put("Furniture", "WoodenTable_01", -5.18f, Tile, -.34f, 180, 1.76f);
        On("Clutter", "wicker_basket_02", "WoodenTable_01", -5.68f, -.34f, 180, .40f);
        On("Clutter", "plastic_container", "WoodenTable_01", -5.07f, -.35f, 185, .36f);
        On("Clutter", "dustpan", "WoodenTable_01", -4.54f, -.34f, 180, .28f);
        Put("Clutter", "trashbag", -6.53f, Tile, -1.98f, 20, .32f);
        Put("Furniture", "folding_wooden_stool", -4.35f, Tile, -1.05f, 0, .33f);
        Wall("Lighting", "industrial_wall_lamp", -5.08f, 1.70f, .11f, 180, .22f);
        Put("Furniture", "steel_frame_shelves_03", 2.65f, Floor, 1.58f, 270, .97f);
        On("Clutter", "long_life_food", "steel_frame_shelves_03", 2.65f, 1.31f, 270, .28f);
        On("Kitchen", "russian_food_cans_01", "steel_frame_shelves_03", 2.65f, 1.60f, 270, .14f);
        On("Kitchen", "plastic_thermos", "steel_frame_shelves_03", 2.65f, 1.84f, 270, .14f);
        Put("Clutter", "plastic_crate_02", 2.63f, Floor, 2.26f, 270, .34f);
        Put("Clutter", "plastic_broom", 2.28f, Floor, 1.08f, 270, .27f, false);
    }

    static void HallAndBathrooms()
    {
        Put("Furniture", "side_table_tall_01", 2.63f, Floor, -2.95f, 270, .38f);
        On("Decor", "antique_ceramic_vase_01", "side_table_tall_01", 2.63f, -2.95f, 0, .19f);
        Wall("Decor", "ornate_mirror_01", 2.91f, 1.29f, -2.95f, 270, .43f);
        Put("Electronics", "vintage_grandfather_clock_01", -1.53f, Floor, 2.95f, 90, .68f);
        Wall("Decor", "fancy_picture_frame_01", -1.91f, 1.49f, 1.32f, 90, .58f);
        Put("Furniture", "WoodenTable_02", 2.57f, Tile, -.49f, 270, .38f);
        On("Clutter", "wicker_basket_01", "WoodenTable_02", 2.57f, -.49f, 270, .25f);
        Wall("Decor", "ornate_mirror_01", 2.91f, 1.22f, -.49f, 270, .36f);
        Put("Furniture", "painted_wooden_stool", -.35f, Tile, 5.67f, 180, .32f);
        On("Clutter", "all_purpose_cleaner", "painted_wooden_stool", -.35f, 5.67f, 180, .12f);
        Wall("Decor", "ornate_mirror_01", -.35f, 1.26f, 5.86f, 180, .33f);
    }

    const float Floor = .075f;
    const float Tile = .129f;

    static void On(string category, string id, string support, float x, float z, float yaw, float length)
    {
        Put(category, id, x, Top(support), z, yaw, length, false);
    }

    static void Wall(string category, string id, float x, float y, float z, float yaw, float length)
    {
        var item = Put(category, id, x, y, z, yaw, length, false);
        var normal = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        var extents = BoundsOf(item).extents;
        item.position += normal * (Mathf.Abs(normal.x) * extents.x + Mathf.Abs(normal.z) * extents.z + .003f);
    }

    static float Top(string id)
    {
        var item = staging.transform.Find(id);
        if (item == null) throw new InvalidOperationException("Нет опоры: " + id);
        return BoundsOf(item).max.y + .005f;
    }

    static Bounds BoundsOf(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("Нет геометрии: " + root.name);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static bool SameName(string a, string b) =>
        string.Equals(NormalizeName(a), NormalizeName(b), StringComparison.OrdinalIgnoreCase);

    static string NormalizeName(string name) =>
        (name ?? "").Replace("(Instance)", "").Replace(" ", "").Replace("_", "").Replace(".", "");

    static Transform Put(string category, string id, float x, float y, float z, float yaw, float length, bool solid = true)
    {
        string directory = Library + category + "/" + id;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(directory + "/" + id + ".fbx");
        if (source == null) throw new InvalidOperationException("Не импортирована модель " + id);
        var holder = new GameObject(id);
        holder.transform.SetParent(staging.transform, false);
        var model = UnityEngine.Object.Instantiate(source, holder.transform, false);
        // Preserve imported FBX axis transforms. Yaw belongs to a separate wrapper.
        foreach (var collider in model.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
        var metadata = JsonUtility.FromJson<Materials>(File.ReadAllText(directory + "/materials.json"));
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var slots = renderer.sharedMaterials;
            var binding = metadata.bindings?.FirstOrDefault(b =>
                SameName(b.name, renderer.name) && b.materials?.Length == slots.Length);
            for (int i = 0; i < slots.Length; i++)
            {
                string name = slots[i] != null ? slots[i].name : "";
                var entry = metadata.materials.FirstOrDefault(m => SameName(m.name, name));
                if (entry == null && binding != null)
                    entry = metadata.materials.FirstOrDefault(m => SameName(m.name, binding.materials[i]));
                if (entry == null && metadata.materials.Length == 1) entry = metadata.materials[0];
                if (entry == null) continue;
                var material = AssetDatabase.LoadAssetAtPath<Material>(directory + "/Materials/" + id + "-" + entry.name + ".mat");
                if (material == null && !string.IsNullOrEmpty(entry.albedo))
                    material = AssetDatabase.LoadAssetAtPath<Material>(directory + "/Materials/" + Path.GetFileNameWithoutExtension(entry.albedo) + ".mat");
                if (material != null) slots[i] = material;
            }
            renderer.sharedMaterials = slots;
        }
        var bounds = BoundsOf(holder.transform);
        float scale = length / Mathf.Max(bounds.size.x, bounds.size.z);
        model.transform.localScale *= scale;
        holder.transform.rotation = Quaternion.Euler(0, yaw, 0);
        bounds = BoundsOf(holder.transform);
        model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        if (solid)
        {
            var rotation = holder.transform.rotation;
            holder.transform.rotation = Quaternion.identity;
            bounds = BoundsOf(holder.transform);
            var box = holder.AddComponent<BoxCollider>();
            box.center = holder.transform.InverseTransformPoint(bounds.center);
            box.size = bounds.size;
            holder.transform.rotation = rotation;
        }
        holder.transform.position = new Vector3(x, y, z);
        return holder.transform;
    }
}
#endif
