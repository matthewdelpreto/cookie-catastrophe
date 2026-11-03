using UnityEngine;

namespace FoxAndFlour
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class BakeryCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var camera = GetComponent<Camera>();
            // Reserve space above and below the room for readable UI without covering the stations.
            camera.rect = new Rect(0, .065f, 1, .805f);
            float aspect = camera.pixelHeight > 0 ? camera.pixelWidth / (float)camera.pixelHeight : 1.5f;
            camera.orthographicSize = Mathf.Max(5.82f, 8.5f / Mathf.Max(.5f, aspect));
            transform.position = new Vector3(8, 4.8f, -10);
        }
    }
}
