using UnityEngine;
// This intentionally incorrect message must produce UNT0006. Never put it in Assets.
public sealed class AnalyzerCanary : MonoBehaviour
{
    private void Update(int invalidArgument) { }
}
