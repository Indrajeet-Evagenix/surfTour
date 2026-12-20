using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace SurfTour.Core
{
    /// <summary>Creates GameRoot after the first scene loads (design 1, 2 "Scene hygiene").</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (GameController.Instance != null) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Main" && scene.name != "") return;
            if (scene.name == "") DisableForeignSceneObjects(scene);
            var root = new GameObject("GameRoot");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<GameController>();
        }

        static void DisableForeignSceneObjects(Scene scene)
        {
            var roots = new List<GameObject>(16);
            scene.GetRootGameObjects(roots);
            for (int i = 0; i < roots.Count; i++)
            {
                Disable<Camera>(roots[i]);
                Disable<AudioListener>(roots[i]);
                Disable<Light>(roots[i]);
                Disable<EventSystem>(roots[i]);
            }
        }

        static void Disable<T>(GameObject root) where T : Behaviour
        {
            var list = new List<T>(4);
            root.GetComponentsInChildren(true, list);
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].enabled) continue;
                list[i].enabled = false;
                GameLog.Info("Disabled scene " + typeof(T).Name + " on '" + list[i].name + "'");
            }
        }
    }
}
