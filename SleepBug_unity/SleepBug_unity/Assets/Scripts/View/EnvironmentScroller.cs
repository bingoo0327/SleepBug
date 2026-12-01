using UnityEngine;

[DefaultExecutionOrder(50)]
public class EnvironmentScroller : MonoBehaviour
{
    public float scrollScale = 1f;
    public float minVisualSpeed = 0.02f;

    DriftSystem _drift;
    Transform _root;

    public Transform WorldRoot => _root;

    public void Bind(DriftSystem drift)
    {
        _drift = drift;
        _root = new GameObject("DeepSeaScroll").transform;
    }

    void LateUpdate()
    {
    }
}
