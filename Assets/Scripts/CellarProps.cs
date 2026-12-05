using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HouseCleaningMission
{
    [SerializeField] BoxCollider cellarShelf;

    void InstallCellarRitualProps(Transform room)
    {
        var saltTin = new GameObject("Overturned salt tin").transform;
        saltTin.SetParent(room, false);
        saltTin.localPosition = new Vector3(1.65f, 0, -.635f);
        saltTin.localRotation = Quaternion.Euler(0, 27, 0);
        var shelf = new GameObject("Low cellar supply shelf").transform;
        shelf.SetParent(room, false);
        shelf.localPosition = new Vector3(-2.744f, 0, -.65f);
        shelf.localRotation = Quaternion.Euler(0, 90, 0);
        cellarShelf = shelf.gameObject.AddComponent<BoxCollider>();
        cellarShelf.center = Vector3.up * .345f;
        cellarShelf.size = new Vector3(1, .69f, .30f);
        var mirror = new GameObject("Covered cellar mirror").transform;
        mirror.SetParent(room, false);
        mirror.localPosition = new Vector3(-2.90f, .97f, shelf.localPosition.z);
        mirror.localRotation = shelf.localRotation;

        var clearGlass = CellarTransparentSurface("Dusty preserving glass",
            new Color(.69f, .64f, .52f, .44f), .32f);
        var oliveGlass = CellarTransparentSurface("Olive preserving glass",
            new Color(.46f, .56f, .41f, .53f), .30f);
        var finishes = new Dictionary<string, Material>
        {
            ["Props oxidized tin"] = Finish("Oxidized tin", new Color(.45f, .39f, .31f), .34f, .40f),
            ["Props rolled tin edge"] = Finish("Rolled tin edges", new Color(.53f, .49f, .41f), .44f, .48f),
            ["Props inside tin"] = Finish("Inside of the salt tin", new Color(.33f, .29f, .25f), .22f, .37f),
            ["Props salt label"] = Finish("Faded table salt label", Color.white, .14f, texture: "MotherHouseCellarSaltTinLabel"),
            ["Props salt bits"] = Finish("Salt inside the tin", new Color(.87f, .84f, .75f), .26f),
            ["Props damp shelf wood"] = Finish("Damp shelf wood", Color.white, .16f, texture: "MotherHouseCellarShelfWood"),
            ["Props rusted iron"] = Finish("Oxidized iron nails", new Color(.34f, .24f, .16f), .21f, .46f),
            ["Props damp cardboard"] = Finish("Damp cardboard", Color.white, .08f, texture: "MotherHouseCellarDampCard"),
            ["Props raw paper edges"] = Finish("Raw cardboard edges", new Color(.49f, .37f, .26f), .08f),
            ["Props dusty bottle glass"] = clearGlass,
            ["Props olive bottle glass"] = oliveGlass,
            ["Props matchbox print"] = Finish("Worn matchbox print", Color.white, .12f, texture: "MotherHouseCellarMatchbox"),
            ["Props match striker"] = Finish("Matchbox striker", new Color(.35f, .19f, .15f), .08f),
            ["Props pale match wood"] = Finish("Match wood", new Color(.71f, .55f, .33f), .09f),
            ["Props match heads"] = Finish("Old match heads", new Color(.56f, .15f, .09f), .12f),
            ["Props charred wick"] = Finish("Cold char", new Color(.10f, .085f, .07f), .09f),
            ["Props cold wax"] = Finish("Pooled candle wax", new Color(.81f, .71f, .54f), .24f),
            ["Mirror aged linen"] = Finish("Dusty mirror linen", Color.white, .10f, texture: "MotherHouseCoveredMirrorLinen"),
            ["Mirror dark oak"] = Finish("Covered mirror dark oak", new Color(.61f, .49f, .37f), .20f,
                texture: "MotherHouseCellarShelfWood"),
            ["Mirror rubbed moulding"] = Finish("Covered mirror rubbed trim", new Color(.34f, .26f, .17f), .29f),
            ["Mirror backed glass"] = Finish("Covered silvered glass", new Color(.61f, .59f, .53f), .87f, .89f),
            ["Mirror iron pins"] = Finish("Covered mirror iron pins", new Color(.25f, .21f, .16f), .37f, .61f),
            ["Mirror worn thread"] = Finish("Covered mirror sewing thread", new Color(.61f, .55f, .42f), .12f)
        };
        Place("MotherHouseCellarSaltTin", saltTin);
        Place("MotherHouseCellarSupplyShelf", shelf);
        Place("MotherHouseCoveredMirror", mirror);

        var scratches = CellarFloorDecal("Fresh scratches in the floorboards",
            "HouseFinish/MotherHouseCellarStoolScratches", Color.white);
        var scratchesRenderer = CellarFace(room, "Stool drag scratches", new Vector3(-.31f, .0018f, .59f),
            Vector3.right * .89f, Vector3.back * 1.01f, new Rect(0, 0, 1, 1), scratches);
        scratchesRenderer.shadowCastingMode = ShadowCastingMode.Off;

        Material Finish(string name, Color tint, float gloss, float metallic = 0, string texture = null)
        {
            var material = Surface(name, tint);
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", metallic);
            if (texture != null)
                material.mainTexture = Resources.Load<Texture2D>("HouseFinish/" + texture);
            return material;
        }

        void Place(string resource, Transform parent)
        {
            var model = Instantiate(Resources.Load<GameObject>("HouseFinish/" + resource), parent, false);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!finishes.TryGetValue(slots[i].name, out var replacement))
                        continue;
                    slots[i] = replacement;
                    if (replacement == clearGlass || replacement == oliveGlass)
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                renderer.sharedMaterials = slots;
            }
        }
    }
}
