using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays the Player's six circular skill icons on the existing Skill 1-3 buttons,
/// and shows a rotating golden-cyan sacred halo around Skill 2 while Buff Hoàng Kim is active.
/// The cooldown Image fillAmount and button events are left untouched.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerSkillIconSwitcher : MonoBehaviour
{
    private readonly Sprite[,] skillSprites = new Sprite[2, 3];
    private readonly Image[] icons = new Image[3];
    private Image skill2ActiveHalo;
    private Sprite skill2ActiveHaloSprite;
    private Player_Combat playerUI;
    private Player_CombatBase combat;
    private bool hasDisplayedForm;
    private bool displayedTransformed;
    private float nextBindAttempt;

    private void Awake()
    {
        playerUI = GetComponent<Player_Combat>();
        combat = GetComponent<Player_CombatBase>();
        for (int form = 0; form < 2; form++)
        {
            for (int skill = 0; skill < 3; skill++)
            {
                string path = string.Format("PlayerSkillIcons/Form{0}_Skill_{1:00}_Icon_Circle_32x32", form + 1, skill + 1);
                skillSprites[form, skill] = Resources.Load<Sprite>(path);
                if (skillSprites[form, skill] == null)
                    Debug.LogWarning("[PlayerSkillIconSwitcher] Missing sprite: " + path, this);
            }
        }
        skill2ActiveHaloSprite = Resources.Load<Sprite>("PlayerSkillIcons/Form2_Skill_02_ActiveHalo");
    }

    private void Update()
    {
        if (playerUI == null || combat == null) return;

        // Scene-bound UI may arrive later than the player. Try again only when needed.
        if ((icons[0] == null || icons[1] == null || icons[2] == null) && Time.unscaledTime >= nextBindAttempt)
        {
            nextBindAttempt = Time.unscaledTime + 0.5f;
            BindIcons();
        }

        if (!hasDisplayedForm || displayedTransformed != combat.isTransformed)
            RefreshIcons();

        // Visually indicate cooldown while preserving the original filled-image mechanics.
        Image[] fills = { playerUI.skill1Fill, playerUI.skill2Fill, playerUI.skill3Fill };
        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] == null) continue;
            Image fill = fills[i];
            float alpha = (fill != null && fill.type == Image.Type.Filled)
                ? Mathf.Lerp(0.46f, 1f, Mathf.Clamp01(fill.fillAmount))
                : 1f;
            icons[i].color = new Color(1f, 1f, 1f, alpha);
        }

        UpdateSkill2BuffHalo();
    }

    private void UpdateSkill2BuffHalo()
    {
        if (skill2ActiveHalo == null) return;

        bool buffActive = combat.isTransformed && combat.IsSkill2BuffActive;
        if (skill2ActiveHalo.gameObject.activeSelf != buffActive)
            skill2ActiveHalo.gameObject.SetActive(buffActive);

        if (!buffActive) return;

        skill2ActiveHalo.rectTransform.Rotate(0f, 0f, -45f * Time.deltaTime);
        float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 6f);
        skill2ActiveHalo.color = new Color(1f, 1f, 1f, pulse);
    }

    private void BindIcons()
    {
        Image[] fills = { playerUI.skill1Fill, playerUI.skill2Fill, playerUI.skill3Fill };
        for (int i = 0; i < fills.Length; i++)
        {
            if (icons[i] != null) continue;

            Button button = fills[i] != null ? fills[i].GetComponentInParent<Button>() : null;
            if (button == null)
            {
                GameObject namedButton = GameObject.Find("BtnSkill" + (i + 1));
                if (namedButton != null) button = namedButton.GetComponent<Button>();
            }
            if (button == null) continue;

            Transform existing = button.transform.Find("PlayerSkillIconArtwork");
            GameObject artwork = existing != null ? existing.gameObject : new GameObject("PlayerSkillIconArtwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            if (existing == null)
            {
                artwork.transform.SetParent(button.transform, false);
                RectTransform rect = (RectTransform)artwork.transform;
                rect.anchorMin = new Vector2(0.10f, 0.10f);
                rect.anchorMax = new Vector2(0.90f, 0.90f);
                rect.anchoredPosition = Vector2.zero;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            // Draw over the original button background, but below its text/cooldown labels.
            artwork.transform.SetAsFirstSibling();
            Image image = artwork.GetComponent<Image>();
            if (image == null) image = artwork.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.type = Image.Type.Simple;
            icons[i] = image;

            // Attach pulsing golden sacred halo around Skill 2 button when Buff Hoàng Kim is active.
            if (i == 1 && skill2ActiveHalo == null && skill2ActiveHaloSprite != null)
            {
                Transform haloExisting = button.transform.Find("HolyBuffActiveHalo");
                GameObject haloGo = haloExisting != null
                    ? haloExisting.gameObject
                    : new GameObject("HolyBuffActiveHalo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                if (haloExisting == null)
                {
                    haloGo.transform.SetParent(button.transform, false);
                    RectTransform hRect = (RectTransform)haloGo.transform;
                    hRect.anchorMin = new Vector2(-0.10f, -0.10f);
                    hRect.anchorMax = new Vector2(1.10f, 1.10f);
                    hRect.anchoredPosition = Vector2.zero;
                    hRect.offsetMin = Vector2.zero;
                    hRect.offsetMax = Vector2.zero;
                }
                Image haloImg = haloGo.GetComponent<Image>();
                if (haloImg == null) haloImg = haloGo.AddComponent<Image>();
                haloImg.sprite = skill2ActiveHaloSprite;
                haloImg.raycastTarget = false;
                haloImg.preserveAspect = true;
                haloImg.type = Image.Type.Simple;
                haloGo.SetActive(false);
                skill2ActiveHalo = haloImg;
            }
        }
        hasDisplayedForm = false;
    }

    private void RefreshIcons()
    {
        int form = combat.isTransformed ? 1 : 0;
        Image[] fills = { playerUI.skill1Fill, playerUI.skill2Fill, playerUI.skill3Fill };

        for (int i = 0; i < icons.Length; i++)
        {
            Sprite targetSprite = skillSprites[form, i];
            if (targetSprite == null) continue;
            if (icons[i] != null) icons[i].sprite = targetSprite;
            if (fills[i] != null) fills[i].sprite = targetSprite;
        }

        displayedTransformed = combat.isTransformed;
        hasDisplayedForm = true;
    }
}
