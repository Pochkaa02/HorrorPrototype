using UnityEngine;

/// <summary>Moves the individual pieces of dry debris as the broom passes.</summary>
public sealed class DebrisSweep : MonoBehaviour
{
    Renderer[] pieces;
    Vector3[] positions;
    Quaternion[] rotations;
    float[] distances;
    int[] order;
    Vector3 direction;
    float visibleProgress;

    public void Initialize(Renderer[] renderers)
    {
        pieces = renderers;
        positions = new Vector3[pieces.Length];
        rotations = new Quaternion[pieces.Length];
        distances = new float[pieces.Length];
        order = new int[pieces.Length];
        for (int i = 0; i < pieces.Length; i++)
        {
            positions[i] = pieces[i].transform.localPosition;
            rotations[i] = pieces[i].transform.localRotation;
            order[i] = i;
        }
    }

    public void Advance(float progress, Vector3 sweepDirection)
    {
        if (progress <= visibleProgress)
            return;

        if (visibleProgress == 0)
        {
            direction = sweepDirection.sqrMagnitude > .01f ? sweepDirection.normalized : Vector3.right;
            for (int i = 0; i < pieces.Length; i++)
                distances[i] = Vector3.Dot(pieces[i].bounds.center - transform.position, direction);
            System.Array.Sort(order, (left, right) => distances[left].CompareTo(distances[right]));
        }

        visibleProgress = progress;
        for (int rank = 0; rank < order.Length; rank++)
        {
            int i = order[rank];
            var piece = pieces[i].transform;
            float offset = .08f + .60f * rank / Mathf.Max(1, order.Length - 1);
            float slide = Mathf.InverseLerp(offset, offset + .26f, progress);
            float eased = 1f - (1f - slide) * (1f - slide);
            float travel = Mathf.Max(.07f, .21f - distances[i]) + .012f * (i % 3);
            Vector3 motion = direction * (travel * eased);
            motion.y = Mathf.Sin(slide * Mathf.PI) * (.004f + .002f * (i % 3));
            piece.localPosition = positions[i] + piece.parent.InverseTransformVector(motion);
            // Imported meshes share an origin. Turn pieces around their own centers.
            piece.localRotation = rotations[i];
            Vector3 center = pieces[i].bounds.center;
            piece.RotateAround(center, Vector3.up, eased * (i % 2 == 0 ? 16f : -12f));
        }
    }

    public void ResetPieces()
    {
        visibleProgress = 0;
        for (int i = 0; i < pieces.Length; i++)
        {
            pieces[i].transform.localPosition = positions[i];
            pieces[i].transform.localRotation = rotations[i];
        }
    }
}
