using UnityEngine;

public enum HouseCleaningKind
{
    Door,
    Broom,
    Mop,
    Rubbish,
    Dust,
    Debris,
    ToolRack,
    Note,
    UtilityDoor,
    CellarDoor,
    CellarMail,
    CellarKey,
    MusicBox,
    Mirror,
    Diary
}

public sealed class HouseCleaningTarget : MonoBehaviour
{
    public HouseCleaningKind Kind;
    public string Id;
    public Transform RelatedGeometry;
    [HideInInspector] public Quaternion SwingRotation;
    [HideInInspector] public bool StartsAjar;
    [TextArea]
    public string Description;
    public bool Collected
    {
        get;
        private set;
    }

    public float WorkSeconds => Kind == HouseCleaningKind.Rubbish ? .45f : Kind == HouseCleaningKind.Dust ? 2.1f : 1.65f;

    MaterialPropertyBlock block;

    public void SetWork(float amount, Vector3 sweepDirection = default)
    {
        amount = Mathf.Clamp01(amount);
        if (Kind == HouseCleaningKind.Dust)
        {
            block ??= new MaterialPropertyBlock();
            block.SetFloat("_CleanAmount", amount);
            foreach (var r in GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(block);
        }
        else if (Kind == HouseCleaningKind.Debris)
            GetComponent<DebrisSweep>()?.Advance(amount, sweepDirection);
    }

    Transform pickup;
    Vector3 restPosition;
    Quaternion restRotation;
    public void PickupPose(Camera view, float amount)
    {
        if (Kind != HouseCleaningKind.Rubbish || transform.childCount == 0)
            return;
        if (pickup == null)
        {
            pickup = transform.GetChild(0);
            restPosition = pickup.localPosition;
            restRotation = pickup.localRotation;
        }

        if (amount <= 0)
        {
            pickup.localPosition = restPosition;
            pickup.localRotation = restRotation;
            return;
        }

        pickup.position = Vector3.Lerp(transform.TransformPoint(restPosition), view.transform.TransformPoint(new Vector3(.2f, -.36f, .45f)), Mathf.SmoothStep(0, 1, amount));
        pickup.rotation = Quaternion.Slerp(transform.rotation * restRotation, view.transform.rotation * Quaternion.Euler(35, 50, 10), amount);
    }

    public void Collect()
    {
        if (Collected)
            return;
        Collected = true;
        gameObject.SetActive(false);
    }

    public void Restore()
    {
        Collected = false;
        gameObject.SetActive(true);
        GetComponent<DebrisSweep>()?.ResetPieces();
        SetWork(0);
    }
}
