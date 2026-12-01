using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public class StartMenuControlManager : MonoBehaviour
{
    [SerializeField] private SceneController sceneController;
    [SerializeField] private GameObject Titles;
    [SerializeField] private GameObject Buttons;
    [SerializeField] private GameObject StartButton;
    [SerializeField] private GameObject TitleButton;
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip[] navigationClips;
    [SerializeField] private AudioClip[] confirmClips;
    [SerializeField] private AudioClip cancelClip;
    [SerializeField] private AudioClip unavailableClip;

    private GameObject lastSelection;
    private InputAction cancelAction;
    private bool transitionPending;

    private void Start()
    {
        SetMenuOpen(false);
        if (EventSystem.current.TryGetComponent(out InputSystemUIInputModule inputModule))
        {
            cancelAction = inputModule.cancel?.action;
            if (cancelAction != null)
                cancelAction.performed += OnCancel;
        }
    }

    private void LateUpdate()
    {
        GameObject selection = EventSystem.current.currentSelectedGameObject;
        if (!transitionPending && Buttons.activeSelf && selection != null && selection != lastSelection)
            PlaySound(PickClip(navigationClips));
        lastSelection = selection;
    }

    private void OnDestroy()
    {
        if (cancelAction != null)
            cancelAction.performed -= OnCancel;
    }

    public void Start_Pressed()
    {
        PlaySound(PickClip(confirmClips));
        SetMenuOpen(true);
    }

    public void CallMoveScene()
    {
        ConfirmThen(() => sceneController.MoveScene("TESTSCENE"));
    }

    public void QuitGame()
    {
        ConfirmThen(() =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
    }

    public void PlayUnavailableSound()
    {
        if (transitionPending)
            return;
        lastSelection = EventSystem.current.currentSelectedGameObject;
        PlaySound(unavailableClip);
    }

    private void OnCancel(InputAction.CallbackContext _)
    {
        if (!Buttons.activeSelf || transitionPending)
            return;
        PlaySound(cancelClip);
        SetMenuOpen(false);
    }

    private void SetMenuOpen(bool open)
    {
        Titles.SetActive(!open);
        Buttons.SetActive(open);
        lastSelection = open ? StartButton : TitleButton;
        EventSystem.current.SetSelectedGameObject(lastSelection);
    }

    private void ConfirmThen(Action action)
    {
        if (transitionPending)
            return;
        transitionPending = true;
        StartCoroutine(PlayConfirmThen(action));
    }

    private IEnumerator PlayConfirmThen(Action action)
    {
        AudioClip clip = PickClip(confirmClips);
        PlaySound(clip);
        if (uiAudio != null && clip != null)
            yield return new WaitForSecondsRealtime(clip.length);
        action();
    }

    private void PlaySound(AudioClip clip)
    {
        if (uiAudio != null && clip != null)
            uiAudio.PlayOneShot(clip);
    }

    private static AudioClip PickClip(AudioClip[] clips)
    {
        return clips is { Length: > 0 } ? clips[UnityEngine.Random.Range(0, clips.Length)] : null;
    }
}
