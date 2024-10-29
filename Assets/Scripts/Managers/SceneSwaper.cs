using System;
using UnityEngine;

namespace Managers
{
    public class SceneSwapper : MonoBehaviour
    {
        public static void ChangeScene(string sceneName)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }
}