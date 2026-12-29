using UnityEngine;
using System.Linq;

/// <summary>Управляет поворотом двери и блокировкой прохода. Не закрывает дверь на игроке.</summary>
public sealed class EpisodeDoorRig
{
    readonly Transform[] hinges;
    readonly Quaternion[] rotations;
    readonly BoxCollider[] leaves;
    readonly Collider blocker;
    readonly CharacterController player;
    private const float RestingGap = .34f;
    float amount, target;
    public bool IsRestingAjar => !Open && target == RestingGap;
    public bool Open
    {
        get;
        private set;
    }

    public EpisodeDoorRig(Transform door, Collider collider, CharacterController controller, bool open)
    {
        hinges = door.GetComponentsInChildren<Transform>().Where(t => t.name == "Door hinge").ToArray();
        rotations = hinges.Select(t => t.localRotation).ToArray();
        leaves = hinges.Select(t => t.GetComponent<BoxCollider>()).ToArray();
        blocker = collider;
        player = controller;
        Set(open, true);
    }

    public void Set(bool open, bool immediate = false)
    {
        if (!open && !immediate && player != null && blocker != null && blocker.bounds.Intersects(player.bounds))
            return;
        Open = open;
        target = open ? 1 : 0;
        if (immediate)
            amount = target;
        Apply();
    }

    public void SetRestingAjar()
    {
        Open = false;
        amount = target = RestingGap;
        Apply();
    }

    public void Ajar(float fraction)
    {
        Open = true;
        target = Mathf.Clamp01(fraction);
    }

    public void Tick(float dt)
    {
        float end = Mathf.MoveTowards(amount, target, Mathf.Max(0, dt) * 1.2f);
        // Даже при пропуске кадра проверяем всю дугу, не только конечную позу.
        while (amount != end)
        {
            float next = Mathf.MoveTowards(amount, end, .02f);
            if (WouldPushPlayer(next)) break;
            amount = next;
        }
        Apply();
    }

    bool WouldPushPlayer(float next)
    {
        if (player == null || !player.enabled) return false;
        Vector3 center = player.transform.TransformPoint(player.center);
        float radius = player.radius + .015f;
        for (int i = 0; i < leaves.Length; i++)
        {
            var leaf = leaves[i];
            if (leaf == null || !leaf.enabled || leaf.isTrigger) continue;
            var hinge = hinges[i];
            Vector3 size = Vector3.Scale(leaf.size, hinge.lossyScale);
            Vector3 offset = Vector3.Scale(leaf.center, hinge.lossyScale);
            Vector3 local = Quaternion.Inverse(hinge.parent.rotation) * (center - hinge.position);
            if (Mathf.Abs(local.y - offset.y) > (Mathf.Abs(size.y) + player.height) * .5f) continue;
            float DistanceSquared(float fraction)
            {
                var rotation = Quaternion.Slerp(Quaternion.identity, rotations[i], Mathf.SmoothStep(0, 1, fraction));
                Vector3 delta = Quaternion.Inverse(rotation) * local - offset;
                float x = Mathf.Max(0, Mathf.Abs(delta.x) - Mathf.Abs(size.x) * .5f);
                float z = Mathf.Max(0, Mathf.Abs(delta.z) - Mathf.Abs(size.z) * .5f);
                return x * x + z * z;
            }
            float distance = DistanceSquared(next);
            // Разрешаем отвести полотно от стоящего вплотную персонажа.
            if (distance < radius * radius && distance < DistanceSquared(amount)) return true;
        }
        return false;
    }

    void Apply()
    {
        for (int i = 0; i < hinges.Length; i++)
            hinges[i].localRotation = Quaternion.Slerp(Quaternion.identity, rotations[i], Mathf.SmoothStep(0, 1, amount));
        if (blocker != null)
            blocker.isTrigger = Open || amount > .12f || (player != null && blocker.bounds.Intersects(player.bounds));
    }
}
