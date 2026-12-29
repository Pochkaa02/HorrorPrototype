using UnityEngine;

public sealed class CleanupTrash : MonoBehaviour
{
    public bool Collected
    {
        get;
        private set;
    }

    public void Collect()
    {
        if (Collected)
            return;
        Collected = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
