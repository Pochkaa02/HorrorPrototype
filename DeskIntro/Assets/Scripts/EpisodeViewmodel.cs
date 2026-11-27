using UnityEngine;

// Clones the actual picked-up tool; no unrelated prop is substituted in first person.
public sealed class EpisodeViewmodel : MonoBehaviour
{
    GameObject broom, mop;
    Vector3 rest = new Vector3(.34f, -.65f, .69f);
    float phase, blend;
    Transform mopYarn;
    Renderer[] mopYarnRenderers;
    HouseCleaningKind selected = HouseCleaningKind.Broom;
    public void Install(HouseCleaningTarget target)
    {
        if (target.Kind != HouseCleaningKind.Broom && target.Kind != HouseCleaningKind.Mop)
            return;
        var copy = Instantiate(target.gameObject, transform);
        copy.name = "Held " + target.Kind;
        foreach (var c in copy.GetComponentsInChildren<Collider>())
            Destroy(c);
        Destroy(copy.GetComponent<HouseCleaningTarget>());
        copy.transform.localPosition = rest;
        copy.transform.localRotation = Quaternion.Euler(8, 0, -17);
        copy.transform.localScale = Vector3.one * .82f;
        foreach (var r in copy.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        if (target.Kind == HouseCleaningKind.Broom)
            broom = copy;
        else
        {
            mop = copy;
            mopYarn = copy.transform.Find("Mop yarn flex");
            if (mopYarn != null) mopYarnRenderers = mopYarn.GetComponentsInChildren<Renderer>();
        }
        copy.SetActive(false);
    }

    public void Animate(HouseCleaningKind? kind, bool working, bool toolsReturned, float dt, Vector3? contact = null, float workProgress = 0f)
    {
        bool tool = kind == HouseCleaningKind.Dust || kind == HouseCleaningKind.Debris;
        if (tool)
            selected = kind == HouseCleaningKind.Dust ? HouseCleaningKind.Mop : HouseCleaningKind.Broom;
        blend = Mathf.MoveTowards(blend, tool && !toolsReturned ? 1 : 0, dt * 5);
        if (working)
            phase += dt * (selected == HouseCleaningKind.Mop ? 5 : 8);
        if (broom != null)
            broom.SetActive(blend > .001f && selected == HouseCleaningKind.Broom);
        if (mop != null)
            mop.SetActive(blend > .001f && selected == HouseCleaningKind.Mop);
        var active = selected == HouseCleaningKind.Mop ? mop : broom;
        if (active == null)
            return;
        float stroke = working ? Mathf.Sin(phase) : 0;
        if (working && contact.HasValue)
        {
            Vector3 toward = Vector3.ProjectOnPlane(transform.position - contact.Value, Vector3.up).normalized;
            bool wiping = selected == HouseCleaningKind.Mop;
            if (!wiping)
            {
                // Two quick pushes across the debris, with a lifted return stroke.
                float pass = Mathf.Repeat(workProgress * 2f, 1f);
                stroke = -Mathf.Cos(pass * Mathf.PI * 2);
            }
            Vector3 lateral = Vector3.Cross(Vector3.up, toward);
            Vector3 axis = (Vector3.up + toward * (wiping ? .34f + stroke * .14f : .40f)).normalized;
            Vector3 travel = wiping ? toward : lateral;
            active.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis)
                * Quaternion.Euler(0, transform.eulerAngles.y + (wiping ? 0 : stroke * 12), 0);
            active.transform.position = contact.Value + axis * (.65f * active.transform.localScale.y)
                + travel * (stroke * (wiping ? .21f : .16f));
            if (!wiping && Mathf.Repeat(workProgress * 2f, 1f) > .5f)
                active.transform.position += Vector3.up * (.055f * (1f - Mathf.Abs(stroke)));
            if (wiping && mopYarn != null)
            {
                float flex = .13f + .08f * Mathf.Abs(Mathf.Cos(phase));
                mopYarn.localScale = new Vector3(1 + flex * .45f, 1 - flex, 1 + flex * .45f);
                mopYarn.localRotation = Quaternion.Euler(Mathf.Cos(phase) * 7, 0, 0);
                // Keep the visible cotton above the surface even while the handle tilts.
                float bottom = float.PositiveInfinity;
                foreach (var renderer in mopYarnRenderers)
                    bottom = Mathf.Min(bottom, renderer.bounds.min.y);
                active.transform.position += Vector3.up * (contact.Value.y - bottom);
            }
            return;
        }

        if (mopYarn != null)
        {
            mopYarn.localScale = Vector3.one;
            mopYarn.localRotation = Quaternion.identity;
        }
        active.transform.localPosition = rest + new Vector3(stroke * .11f, -(1 - blend) * .8f, Mathf.Abs(stroke) * .10f);
        active.transform.localRotation = Quaternion.Euler(8 + Mathf.Abs(stroke) * 8, stroke * 9, -17 + stroke * 13);
    }
}
