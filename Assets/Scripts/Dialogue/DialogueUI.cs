using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn vào DialoguePanel trên Canvas.
/// Chỉ hiển thị dữ liệu — không chứa game logic.
/// NextButton.OnClick → DialogueManager.Instance.OnNext()
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("Panel gốc")]
    [SerializeField] private GameObject _panel;

    [Header("NPC Info")]
    [SerializeField] private Image    _portrait;
    [SerializeField] private TMP_Text _npcName;

    [Header("Dialogue")]
    [SerializeField] private TMP_Text _dialogueText;
    [SerializeField] private Button   _nextButton;
    [SerializeField] private Button   _closeButton;

    [Header("Choice")]
    [SerializeField] private GameObject _choicePanel;
    [SerializeField] private GameObject _choiceButtonPrefab;
    [SerializeField] private Button     _yesButton;
    [SerializeField] private Button     _noButton;

    private readonly List<GameObject> _choiceInstances = new();

    private void Start()
    {
        // Tự động tìm NextButton trong các object con nếu chưa được gán
        if (_nextButton == null)
        {
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                if (btn.gameObject.name.ToLower().Contains("next"))
                {
                    _nextButton = btn;
                    break;
                }
            }
        }

        // Tự động tìm CloseButton trong các object con nếu chưa được gán
        if (_closeButton == null)
        {
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons)
            {
                if (btn.gameObject.name.ToLower().Contains("close"))
                {
                    _closeButton = btn;
                    break;
                }
            }
        }

        // Tự động tìm YesButton & NoButton trong ChoicePanel nếu chưa gán
        if (_choicePanel != null)
        {
            var choiceButtons = _choicePanel.GetComponentsInChildren<Button>(true);
            if (_yesButton == null && choiceButtons.Length > 0)
            {
                _yesButton = choiceButtons[0];
            }
            if (_noButton == null && choiceButtons.Length > 1)
            {
                _noButton = choiceButtons[1];
            }
        }

        // Đăng ký sự kiện
        if (_nextButton != null)
        {
            _nextButton.onClick.RemoveAllListeners();
            _nextButton.onClick.AddListener(() =>
            {
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.OnNext();
                }
            });
        }

        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveAllListeners();
            _closeButton.onClick.AddListener(() =>
            {
                if (DialogueManager.Instance != null)
                {
                    DialogueManager.Instance.Close();
                }
            });
        }
    }

    // ── Basic (Villager / Quest single line) ─────────────────────────────────

    public void ShowBasic(NPCData npc, string text)
    {
        if (_panel == null)
        {
            Debug.LogError("[DialogueUI] _panel chưa được gán trong Inspector!");
            return;
        }

        _panel.SetActive(true);
        ApplyNPCInfo(npc);
        ApplyDialogueText(text);
        if (_nextButton   != null) _nextButton.gameObject.SetActive(true);
        if (_closeButton  != null) _closeButton.gameObject.SetActive(true);
        ClearChoices();
        if (_choicePanel  != null) _choicePanel.SetActive(false);
    }

    // ── Choices (Quest confirm: Có / Không) ──────────────────────────────────

    public void ShowChoices(NPCData npc, string text, (string label, Action callback)[] choices)
    {
        if (_panel == null)
        {
            Debug.LogError("[DialogueUI] _panel chưa được gán trong Inspector!");
            return;
        }

        _panel.SetActive(true);
        ApplyNPCInfo(npc);
        ApplyDialogueText(text);
        if (_nextButton   != null) _nextButton.gameObject.SetActive(false);
        if (_closeButton  != null) _closeButton.gameObject.SetActive(true);
        ClearChoices();
        if (_choicePanel  != null) _choicePanel.SetActive(true);

        // Ưu tiên 1: Sử dụng 2 nút cố định _yesButton và _noButton (Nút "Có" & "Không")
        if (_yesButton != null && _noButton != null)
        {
            _yesButton.gameObject.SetActive(choices != null && choices.Length > 0);
            _noButton.gameObject.SetActive(choices != null && choices.Length > 1);

            if (choices != null && choices.Length > 0)
            {
                var lbl = _yesButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = choices[0].label;
                    lbl.enableAutoSizing = true;
                    lbl.fontSizeMin = 22f;
                    lbl.fontSizeMax = 45f;
                }
                var cb0 = choices[0].callback;
                _yesButton.onClick.RemoveAllListeners();
                _yesButton.onClick.AddListener(() => cb0?.Invoke());
            }

            if (choices != null && choices.Length > 1)
            {
                var lbl = _noButton.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = choices[1].label;
                    lbl.enableAutoSizing = true;
                    lbl.fontSizeMin = 22f;
                    lbl.fontSizeMax = 45f;
                }
                var cb1 = choices[1].callback;
                _noButton.onClick.RemoveAllListeners();
                _noButton.onClick.AddListener(() => cb1?.Invoke());
            }
            return;
        }

        // Ưu tiên 2: Tạo nút động từ Prefab nếu có gán _choiceButtonPrefab
        if (_choiceButtonPrefab == null || _choicePanel == null) return;

        foreach (var (label, callback) in choices)
        {
            var go  = Instantiate(_choiceButtonPrefab);
            go.transform.SetParent(_choicePanel.transform, false);
            var btn = go.GetComponent<Button>();
            var lbl = go.GetComponentInChildren<TMP_Text>();

            if (lbl != null) lbl.text = label;
            var cb = callback;
            btn.onClick.AddListener(() => cb?.Invoke());
            _choiceInstances.Add(go);
        }
    }

    public void Hide()
    {
        if (_panel != null) _panel.SetActive(false);
        ClearChoices();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ApplyDialogueText(string text)
    {
        if (_dialogueText == null) return;
        _dialogueText.text             = text;
        _dialogueText.enableAutoSizing = true;
        _dialogueText.fontSizeMin      = 24f;
        _dialogueText.fontSizeMax      = 40f;
    }

    private void ApplyNPCInfo(NPCData npc)
    {
        if (npc == null)
        {
            if (_portrait != null) _portrait.enabled = false;
            if (_npcName  != null) _npcName.text     = "";
            return;
        }

        if (_portrait != null)
        {
            _portrait.enabled        = npc.portrait != null;
            _portrait.sprite         = npc.portrait;
            _portrait.preserveAspect = true;
        }
        if (_npcName  != null) _npcName.text    = npc.npcName;
    }

    private void ClearChoices()
    {
        if (_yesButton != null) _yesButton.gameObject.SetActive(false);
        if (_noButton  != null) _noButton.gameObject.SetActive(false);

        foreach (var go in _choiceInstances) Destroy(go);
        _choiceInstances.Clear();
    }
}
