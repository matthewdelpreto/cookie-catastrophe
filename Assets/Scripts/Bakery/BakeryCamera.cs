// imports
using UnityEngine;

namespace FoxAndFlour
{
    // update camera in edit mode and play mode
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class BakeryCamera : MonoBehaviour
    {
        //--------------------------------------------------
        // CAMERA POSITION AND ZOOM
        //--------------------------------------------------
        // update camera view
        void LateUpdate()
        {
            // get camera component
            var camera = GetComponent<Camera>();
            // leave space at top and bottom for ui
            camera.rect = new Rect(0, .065f, 1, .805f);
            // adjust zoom based on window size
            float aspect = camera.pixelHeight > 0 ? camera.pixelWidth / (float)camera.pixelHeight : 1.5f;
            camera.orthographicSize = Mathf.Max(5.82f, 8.5f / Mathf.Max(.5f, aspect));
            // center camera on bakery
            transform.position = new Vector3(8, 4.8f, -10);
        }
    }
}
