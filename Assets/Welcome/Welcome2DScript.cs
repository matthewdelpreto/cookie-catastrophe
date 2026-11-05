using UnityEngine;

namespace Unity.U2D.Welcome
{
    //--------------------------------------------------
    // UNITY WELCOME PAGE (TEMPLATE HELPER)
    //--------------------------------------------------
    // add welcome asset to create menu
    [CreateAssetMenu(fileName = "Welcome2DScript", menuName = "Welcome/Welcome2DScript")]
    class Welcome2DScript : ScriptableObject
    {
        // open unity 2d page in browser
        public static void Open2DLandingPage()
        {
            Application.OpenURL("https://unity.com/features/2d");
        }
    }
}
