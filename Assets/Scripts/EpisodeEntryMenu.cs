using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public sealed class EpisodeEntryMenu : MonoBehaviour
{
    readonly List<Behaviour> suspended = new List<Behaviour>();
    Camera intro;
    GUIStyle title, text, button;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void ShowIfCheckpoint()
    {
        if (SceneManager.GetActiveScene().name != "Prologue")
            return;
        EpisodeSave.ImportPreviousProgress();
        if (!EpisodeSave.Load(out _))
            return;
        if (Object.FindFirstObjectByType<EpisodeEntryMenu>() != null)
            return;
        new GameObject("Episode checkpoint menu").AddComponent<EpisodeEntryMenu>().Prepare();
    }

    void Prepare()
    {
        intro = Camera.main;
        foreach (var shot in Object.FindObjectsByType<IntroShot>(FindObjectsSortMode.None))
            if (shot.enabled)
            {
                shot.enabled = false;
                suspended.Add(shot);
            }

        foreach (var interaction in Object.FindObjectsByType<DeskInteraction>(FindObjectsSortMode.None))
            if (interaction.enabled)
            {
                interaction.enabled = false;
                suspended.Add(interaction);
            }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ContinueSaved()
    {
        if (intro == null)
            return;
        StoryInventory.CollectHouseKeys();
        HouseTravel.Enter(true);
        Destroy(gameObject);
    }

    public static void Restart()
    {
        EpisodeSave.NewGame();
        StoryInventory.ResetForNewGame();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Prologue");
    }

    void OnGUI()
    {
        if (title == null)
        {
            var font = Resources.Load<Font>("ObjectiveFont");
            title = new GUIStyle(GUI.skin.label)
            {font = font, fontSize = 32, normal = {textColor = new Color(.93f, .89f, .78f)}};
            text = new GUIStyle(title)
            {fontSize = 18};
            button = new GUIStyle(GUI.skin.button)
            {font = font, fontSize = 20};
        }

        GUI.depth = -100;
        var old = GUI.color;
        GUI.color = new Color(.018f, .02f, .025f, .98f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
        float x = Screen.width / 2f - 190, y = Screen.height / 2f - 150;
        GUI.Label(new Rect(x, y, 380, 65), Application.productName.ToUpperInvariant(), title);
        GUI.Label(new Rect(x, y + 60, 380, 45), "Бета-версия  /  Сохранённая игра", text);
        if (GUI.Button(new Rect(x, y + 130, 380, 55), "Продолжить", button))
        {
            ContinueSaved();
        }

        if (GUI.Button(new Rect(x, y + 205, 380, 55), "Новая игра", button))
        {
            EpisodeSave.NewGame();
            StoryInventory.ResetForNewGame();
            foreach (var item in suspended)
                if (item != null)
                    item.enabled = true;
            Destroy(gameObject);
        }
    }
}
