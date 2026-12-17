using UnityEngine;

public class UICloudRefreshOnEnable : MonoBehaviour
{
    private void OnEnable()
    {
        UICloudSpawner cloudSpawner =
            GetComponentInParent<UICloudSpawner>();

        if (cloudSpawner != null)
        {
            cloudSpawner.RequestRegenerate();
        }
    }
}
