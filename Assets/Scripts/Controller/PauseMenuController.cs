using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class PauseMenuController : MonoBehaviour
{
    [Header("Menu Objects")]
    public GameObject _pauseMenuUI;
    private bool _isPaused = false;

    [Header("Levels To Load")]
    public string _menuScene;

    [Header("Nav: Pause Menu Buttons")]
    public List<Button> pauseMenuButtons = new List<Button>();

    private static readonly Color SelectedColor = new Color(1f, 0.8f, 0.25f, 1f);

    private int _currentIndex = 0;
    private bool _blockInputThisFrame = false;
    private StandaloneInputModule _inputModule;
    private InputAction _pauseAction;

    void Start()
    {
        if ((pauseMenuButtons == null || pauseMenuButtons.Count < 2) && _pauseMenuUI != null)
        {
            // se a lista do Inspector estiver incompleta, usa os botões que existem dentro do painel de pausa
            pauseMenuButtons = new List<Button>(_pauseMenuUI.GetComponentsInChildren<Button>(true));
            Debug.Log($"PauseMenuController: {pauseMenuButtons.Count} botões encontrados no painel de pausa.");
        }

        // o estado "selecionado" do Button é quase branco por defeito: fica com o dourado do painel de compra
        foreach (Button btn in pauseMenuButtons)
        {
            if (btn == null) continue;
            ColorBlock colors = btn.colors;
            colors.selectedColor = SelectedColor;
            colors.highlightedColor = SelectedColor;
            btn.colors = colors;
        }

        if (EventSystem.current != null)
            _inputModule = EventSystem.current.GetComponent<StandaloneInputModule>();

        _pauseAction = InputSystem.actions != null ? InputSystem.actions.FindAction("PauseMenu") : null;
        if (_pauseAction == null)
        {
            Debug.LogError("PauseMenuController: a ação 'PauseMenu' não existe no InputSystem_Actions. Pausa desativada.");
            return;
        }
        if (!_pauseAction.enabled) _pauseAction.Enable();
    }

    void Update()
    {
        // Esc pausa/retoma; a ação 'PauseMenu' também funciona se existir
        Keyboard pauseKb = Keyboard.current;
        bool pausePressed = (_pauseAction != null && _pauseAction.WasPressedThisDynamicUpdate())
                            || (pauseKb != null && pauseKb.escapeKey.wasPressedThisFrame);
        if (pausePressed)
        {
            if (_isPaused) ResumeGame();
            else PauseGame();
            return;
        }

        if (!_isPaused) return;
        if (_blockInputThisFrame) { _blockInputThisFrame = false; return; }

        HandleKeyboardNavigation();
    }

    void HandleKeyboardNavigation()
    {
        if (pauseMenuButtons == null || pauseMenuButtons.Count == 0) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.downArrowKey.wasPressedThisFrame) { _currentIndex = Wrap(_currentIndex + 1, pauseMenuButtons.Count); FocusItem(_currentIndex); }
        if (kb.upArrowKey.wasPressedThisFrame)   { _currentIndex = Wrap(_currentIndex - 1, pauseMenuButtons.Count); FocusItem(_currentIndex); }

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
        {
            _blockInputThisFrame = true;
            pauseMenuButtons[_currentIndex].onClick.Invoke();
        }
    }

    void FocusItem(int index)
    {
        if (pauseMenuButtons == null || index < 0 || index >= pauseMenuButtons.Count) return;
        Button btn = pauseMenuButtons[index];
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(btn.gameObject);
            btn.Select();
        }
        TriggerNarration(btn);
    }

    void TriggerNarration(Button btn)
    {
        string name = btn.gameObject.name.ToLower();
        if (name.Contains("resume"))                               Narrate_Resume();
        else if (name.Contains("return") || name.Contains("menu")) Narrate_ReturnToMenu();
    }

    int Wrap(int value, int count) { return (value % count + count) % count; }

    public void Narrate_Resume()       => SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_ResumeGame);
    public void Narrate_ReturnToMenu() => SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_ReturnToMainMenu);

    public void ResumeGame()
    {
        _pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        _isPaused = false;
        SetSoundPaused(false);
        if (_inputModule != null) _inputModule.enabled = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        Debug.Log("Game Resumed");
    }

    public void PauseGame()
    {
        _pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        _isPaused = true;
        SetSoundPaused(true);
        _blockInputThisFrame = true;
        if (_inputModule != null) _inputModule.enabled = false;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        _currentIndex = 0;
        FocusItem(_currentIndex);
        Debug.Log("Game Paused");
    }

    // música e efeitos param ao pausar; a narração continua para se ouvir o menu
    void SetSoundPaused(bool paused)
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.SetAmbientPaused(paused);
    }

    public void ReturnMenu()
    {
        Time.timeScale = 1f;
        SetSoundPaused(false);
        UnityEngine.SceneManagement.SceneManager.LoadScene(_menuScene);
        Debug.Log("Returned to Menu");
    }
}