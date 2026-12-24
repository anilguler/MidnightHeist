using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ana menü sahnesi. Play ve Quit butonlarının OnClick'ine bu metotları bağla.
/// Açılışta ilk butonu seçer: klavye ve gamepad ile gezilebilir.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] string firstLevelScene = "Level01";
    [SerializeField] Selectable firstSelected;

    void Start()
    {
        Time.timeScale = 1f;
        if (firstSelected != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }

    public void Play()
    {
        SceneManager.LoadScene(firstLevelScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
