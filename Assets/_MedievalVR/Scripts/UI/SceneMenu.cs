using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalVR.UI
{
    public sealed class SceneMenu : MonoBehaviour
    {
        [SerializeField] string menuScene = "Menu";
        [SerializeField] string arenaScene = "MainGame";

        bool loading;

        void Awake() => ArenaOptions.ApplySavedVolume();

        public void EnterArena() => Load(arenaScene);
        public void OpenMenu() => Load(menuScene);

        void Load(string scene)
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Falta la escena " + scene + " en la compilación.", this);
                return;
            }

            loading = true;
            SceneManager.LoadSceneAsync(scene);
        }
    }
}
