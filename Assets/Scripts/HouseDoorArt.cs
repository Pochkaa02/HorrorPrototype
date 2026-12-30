using UnityEngine;
using System.Collections.Generic;

/// <summary>Fits the Blender door leaves to the existing hinge and collision geometry.</summary>
public sealed class HouseDoorArt : MonoBehaviour
{
    readonly List<Material> owned = new List<Material>();
    Material utility, utilityPanel, cellar, cellarPanel, walnut, panel, paint, paintPanel, brass, steel, glass;
    GameObject entryPrefab, roomPrefab;

    void Awake()
    {
        entryPrefab = Resources.Load<GameObject>("HouseFinish/Entry/Door");
        roomPrefab = Resources.Load<GameObject>("HouseFinish/MotherHouseRoomDoor");
        var wood = Resources.Load<Texture2D>("HouseFinish/DoorWalnutGrain");
        var plaster = Resources.Load<Texture2D>("HallMaterials/PlasterColor");
        var wear = Resources.Load<Texture2D>("HallMaterials/PlasterNormal");
        walnut = Finish("Walnut rails and stiles", new Color(.57f, .45f, .34f), wood, null, .22f);
        panel = Finish("Recessed walnut panels", new Color(.46f, .36f, .27f), wood, null, .15f);
        utility = Finish("Aged green door", new Color(.53f,.61f,.53f), plaster, wear, .27f);
        utilityPanel = Finish("Green field", new Color(.44f,.52f,.46f), plaster, wear, .18f);
        cellar = Finish("Smoked oak", new Color(.43f,.34f,.26f), wood, null, .19f);
        cellarPanel = Finish("Dark oak field", new Color(.34f,.27f,.22f), wood, null, .14f);
        paint = Finish("Weathered entrance paint", new Color(.76f, .70f, .59f), plaster, wear, .10f);
        paintPanel = Finish("Recessed painted panels", new Color(.66f, .61f, .52f), plaster, wear, .09f);
        brass = Hardware("Worn brass", new Color(.43f, .29f, .13f), .54f, .48f);
        steel = Hardware("Dulled hinge steel", new Color(.28f, .25f, .19f), .56f, .36f);
        glass = new Material(Resources.Load<Shader>("HouseFinish/WindowGlass")) { name = "Frosted door glazing" };
        glass.SetColor("_Tint", new Color(.21f, .29f, .35f, .68f));
        owned.Add(glass);
    }

    public void FitLeaf(Transform hinge, bool entrance, bool basement)
    {
        var oldRenderers = hinge.GetComponentsInChildren<Renderer>();
        var collider = hinge.GetComponent<BoxCollider>();
        var mount = new GameObject(entrance ? "Blender entry leaf" : "Blender room leaf").transform;
        mount.SetParent(hinge, false);
        mount.localPosition = collider.center;
        // Fit width and height to the existing fitted leaf. Hardware retains its depth.
        mount.localScale = new Vector3(collider.size.x / (entrance ? .90f : .78f), collider.size.y / 2.02f, 1);

        var leaf = Instantiate(entrance ? entryPrefab : roomPrefab, mount, false);
        leaf.transform.localRotation = Quaternion.Euler(0, 180, 0);
        foreach (var renderer in leaf.GetComponentsInChildren<MeshRenderer>())
        {
            if (renderer.name.StartsWith("Basement cylinder"))
            {
                renderer.gameObject.SetActive(basement);
                if (basement)
                    renderer.sharedMaterial = brass;
                continue;
            }

            var materialName = renderer.sharedMaterial.name;
            renderer.sharedMaterial = SelectMaterial(materialName);
            Vector3 p = hinge.position;
            bool enamel = Mathf.Abs(p.z - 2.8f) < .2f || (Mathf.Abs(p.z - 4.2f) < .2f && p.x < 0)
                || (Mathf.Abs(p.x) < .2f && Mathf.Abs(p.z) < .9f);
            if (!entrance && (enamel || basement))
            {
                if (renderer.sharedMaterial == walnut) renderer.sharedMaterial = basement ? cellar : utility;
                if (renderer.sharedMaterial == panel) renderer.sharedMaterial = basement ? cellarPanel : utilityPanel;
            }
            if (renderer.sharedMaterial == glass)
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // The original animated hinge and its collider still handle interaction and movement.
        foreach (var renderer in oldRenderers)
            renderer.enabled = false;
    }

    Material SelectMaterial(string name)
    {
        if (name == "CedarEntryfrost") return glass;
        if (name == "CedarEntryold brass") return brass;
        if (name == "CedarEntrybronze" || name == "CedarEntrypatina" || name == "CedarEntryink") return steel;
        if (name == "CedarEntrymoulding") return panel;
        if (name.StartsWith("Walnut field")) return panel;
        if (name.StartsWith("Aged porch")) return paint;
        if (name.StartsWith("Recessed porch")) return paintPanel;
        if (name.StartsWith("Worn brass")) return brass;
        if (name.StartsWith("Dull steel")) return steel;
        if (name.StartsWith("Obscured")) return glass;
        return walnut;
    }

    Material Finish(string name, Color color, Texture texture, Texture normal, float smoothness)
    {
        var material = new Material(Resources.Load<Shader>("HallSurface")) { name = name, color = color };
        material.SetTexture("_MainTex", texture);
        if (normal != null) material.SetTexture("_BumpMap", normal);
        material.SetFloat("_Scale", 1.15f);
        material.SetFloat("_Smoothness", smoothness);
        owned.Add(material);
        return material;
    }

    Material Hardware(string name, Color color, float metallic, float gloss)
    {
        var material = new Material(Shader.Find("Standard")) { name = name, color = color };
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", gloss);
        owned.Add(material);
        return material;
    }

    void OnDestroy()
    {
        foreach (var material in owned)
            Destroy(material);
    }
}
