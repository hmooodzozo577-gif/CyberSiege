using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Device inspection: name, clue, three responses with their energy cost, and feedback.
    /// The threat name stays hidden until the correct response. A wrong response keeps the panel open.
    /// Time and health drain keep running while the panel is open (only the player stops).
    /// </summary>
    public class InspectionPanel : MonoBehaviour
    {
        public GameObject root;
        public RectTransform panelRect;
        public Image frame;
        public Image headerIcon;
        public ModalScope scope;
        public LocalizedLabel titleLabel;
        public LocalizedLabel deviceLabel;
        public LocalizedLabel clueLabel;
        public LocalizedLabel energyLabel;
        public LocalizedLabel insufficientLabel;
        public LocalizedLabel feedbackLabel;
        public ActionButtonView[] actionButtons;
        public Button closeButton;
        public float panelOffsetX = 262f;
        public float autoCloseSeconds = 2.4f;

        GameplayController game;
        RoundTarget target;
        ThreatDefinition threat;
        bool resolved;
        float autoCloseAt = -1f;

        public bool IsOpen => root != null && root.activeSelf;
        public string TargetId => target?.ServerId;
        public bool Resolved => resolved;

        public void Init(GameplayController owner)
        {
            game = owner;
            var catalog = GameCatalog.Instance;
            closeButton.onClick.AddListener(Close);
            scope.onCancel = Close;
            for (int i = 0; i < actionButtons.Length; i++)
            {
                var view = actionButtons[i];
                var def = i < catalog.actions.Length ? catalog.actions[i] : null;
                if (def == null)
                {
                    view.gameObject.SetActive(false);
                    continue;
                }
                view.actionId = def.actionId;
                view.icon.sprite = def.icon;
                view.nameLabel.SetKey(def.nameKey);
                view.button.onClick.AddListener(() => ChooseAction(view.actionId));
            }
            root.SetActive(false);
        }

        public void Open(RoundTarget t, bool placeOnLeft)
        {
            target = t;
            threat = GameCatalog.Instance.GetThreat(t.ThreatId);
            resolved = false;
            autoCloseAt = -1f;
            panelRect.anchoredPosition = new Vector2(placeOnLeft ? -panelOffsetX : panelOffsetX, panelRect.anchoredPosition.y);
            var skin = GameCatalog.Instance.ui;
            frame.sprite = skin.panelAlert;
            headerIcon.sprite = skin.statusAlert;
            titleLabel.SetKey("inspect.title");
            titleLabel.SetColor(UIFactory.Coral);
            deviceLabel.SetKey("inspect.device", t.ServerId, new LocKey(t.DeviceTypeKey));
            clueLabel.SetKey(threat != null ? threat.GetClueKey(t.ClueVariant) : string.Empty);
            feedbackLabel.SetRaw(string.Empty);
            root.SetActive(true);
            RefreshButtons();
            FocusFirstAction();
        }

        public void Close()
        {
            if (!IsOpen) return;
            autoCloseAt = -1f;
            root.SetActive(false);
            target = null;
        }

        void Update()
        {
            if (autoCloseAt > 0f && Time.time >= autoCloseAt) Close();
        }

        public ActionResult ChooseAction(string actionId)
        {
            if (!IsOpen || resolved || target == null || game == null)
                return new ActionResult { Type = ActionResultType.RoundOver, ActionId = actionId };

            var result = game.SubmitAction(target.ServerId, actionId);
            var clips = AudioManager.Clips;
            switch (result.Type)
            {
                case ActionResultType.Correct:
                    resolved = true;
                    frame.sprite = GameCatalog.Instance.ui.panelSuccess;
                    headerIcon.sprite = GameCatalog.Instance.ui.statusSecured;
                    titleLabel.SetKey("inspect.secured_title", target.ServerId);
                    titleLabel.SetColor(UIFactory.Green);
                    feedbackLabel.SetKey("inspect.correct", new LocKey(threat != null ? threat.explanationKey : string.Empty));
                    feedbackLabel.SetColor(UIFactory.Green);
                    if (clips != null) AudioManager.PlaySfx(clips.correct);
                    autoCloseAt = Time.time + autoCloseSeconds;
                    RefreshButtons();
                    var es = UnityEngine.EventSystems.EventSystem.current;
                    if (es != null) es.SetSelectedGameObject(closeButton.gameObject);
                    break;
                case ActionResultType.Wrong:
                    feedbackLabel.SetKey("inspect.wrong");
                    feedbackLabel.SetColor(UIFactory.Coral);
                    if (clips != null) AudioManager.PlaySfx(clips.wrong);
                    RefreshButtons();
                    break;
                case ActionResultType.InsufficientEnergy:
                    feedbackLabel.SetKey("inspect.insufficient");
                    feedbackLabel.SetColor(UIFactory.Amber);
                    if (clips != null) AudioManager.PlaySfx(clips.denied);
                    break;
            }
            return result;
        }

        public void RefreshButtons()
        {
            if (game == null) return;
            var round = game.Round;
            energyLabel.SetKey("inspect.energy", round.Energy, round.StartEnergy);
            bool anyUnaffordable = false;
            foreach (var view in actionButtons)
            {
                if (string.IsNullOrEmpty(view.actionId)) continue;
                int cost = round.GetActionCost(view.actionId);
                bool affordable = round.Energy >= cost;
                if (!affordable) anyUnaffordable = true;
                view.button.interactable = !resolved && affordable;
                view.costLabel.SetKey("inspect.cost", cost);
                view.costLabel.SetColor(affordable ? UIFactory.Amber : UIFactory.Coral);
            }
            insufficientLabel.gameObject.SetActive(anyUnaffordable && !resolved);
        }

        public bool IsActionInteractable(string actionId)
        {
            foreach (var view in actionButtons)
                if (view.actionId == actionId) return view.button.interactable;
            return false;
        }

        void FocusFirstAction()
        {
            Selectable first = closeButton;
            foreach (var view in actionButtons)
            {
                if (!view.button.IsInteractable()) continue;
                first = view.button;
                break;
            }
            scope.defaultSelection = first;
            scope.FocusDefault();
        }
    }
}
