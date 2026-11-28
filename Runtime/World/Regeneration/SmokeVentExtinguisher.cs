using UnityEngine;
using UnityEngine.SceneManagement;
using Velum.Core;

namespace Velum.World
{
    public sealed class SmokeVentExtinguisher : MonoBehaviour
    {
        private const string NestAd = "SmokeVentNest";

        private void Start()
        {
            if (RegrowthDirector.HasStarted) Sondur();
        }

        private void OnEnable()
        {
            VelumEvents.RegrowthStarted += Sondur;
            SceneManager.sceneLoaded += SahneYuklendi;
        }

        private void OnDisable()
        {
            VelumEvents.RegrowthStarted -= Sondur;
            SceneManager.sceneLoaded -= SahneYuklendi;
        }

        private void SahneYuklendi(Scene scene, LoadSceneMode mode)
        {
            if (RegrowthDirector.HasStarted) Sondur();
        }

        private void Sondur()
        {
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name.Contains(NestAd)) t.gameObject.SetActive(false);
        }
    }
}
