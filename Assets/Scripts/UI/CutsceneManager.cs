using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class CutsceneManager : MonoBehaviour
{
    [Header("Panel komik (urut 1 sampai 6)")]
    public GameObject[] panels;

    [Header("Scene setelah cutscene selesai")]
    public string nextSceneName = "Level1";

    [Header("Durasi fade (detik)")]
    public float fadeDuration = 0.5f;

    private int currentPanel = 0;
    private bool isFading = false;

    private void Start()
    {
        ShowPanel(0);
    }

    private void Update()
    {
        if (isFading) return;

        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            NextPanel();
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            NextPanel();
        }
    }

    private void NextPanel()
    {
        StartCoroutine(FadeAndSwitch());
    }

    private IEnumerator FadeAndSwitch()
    {
        isFading = true;

        // Fade out panel sekarang
        CanvasGroup currentGroup = panels[currentPanel].GetComponent<CanvasGroup>();
        yield return Fade(currentGroup, 1f, 0f);
        panels[currentPanel].SetActive(false);

        currentPanel++;

        // Panel terakhir sudah lewat, pindah scene
        if (currentPanel >= panels.Length)
        {
            LoadingScreenManager.LoadScene(nextSceneName);
            yield break;
        }

        // Fade in panel berikutnya
        panels[currentPanel].SetActive(true);
        CanvasGroup nextGroup = panels[currentPanel].GetComponent<CanvasGroup>();
        yield return Fade(nextGroup, 0f, 1f);

        isFading = false;
    }

    private IEnumerator Fade(CanvasGroup group, float from, float to)
    {
        if (group == null) yield break;

        float elapsed = 0f;
        group.alpha = from;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            yield return null;
        }

        group.alpha = to;
    }

    private void ShowPanel(int index)
    {
        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] == null) continue;

            panels[i].SetActive(i == index);

            CanvasGroup group = panels[i].GetComponent<CanvasGroup>();
            if (group != null)
                group.alpha = (i == index) ? 1f : 0f;
        }
    }
}