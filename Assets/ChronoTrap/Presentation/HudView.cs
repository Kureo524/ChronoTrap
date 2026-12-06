using System;
using System.Collections.Generic;
using ChronoTrap.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace ChronoTrap.Presentation
{
    // Interface UI Toolkit (Resources/UI/Game.uxml). Ne contient pas de logique de jeu :
    // elle affiche le Puzzle et remonte les clics sous forme d'événements.
    public sealed class HudView
    {
        public event Action Wait, EndLoop, Undo, Redo, RestartLoop, RestartLevel, OpenMenu, Quit;
        public event Action ResultPrimary, ResultSecondary, ResultMenu;
        public event Action<int> LevelChosen;

        private readonly VisualElement _root, _hud, _menu, _result, _timeline, _levelList;
        private readonly VisualElement _portrait;
        private readonly Label _title, _objective, _turn, _name, _loop, _ability, _status, _hint;
        private readonly Label _resultTitle, _resultText;
        private readonly Button _wait, _endLoop, _undo, _redo, _restartLoop, _resultPrimary, _resultSecondary;

        public HudView(VisualElement root)
        {
            _root = root;
            _hud = root.Q("hud");
            _menu = root.Q("menu");
            _result = root.Q("result");
            _timeline = root.Q("timeline");
            _levelList = root.Q("level-list");
            _portrait = root.Q("current-portrait");
            _title = root.Q<Label>("level-title");
            _objective = root.Q<Label>("objective");
            _turn = root.Q<Label>("turn-counter");
            _name = root.Q<Label>("current-name");
            _loop = root.Q<Label>("current-loop");
            _ability = root.Q<Label>("current-ability");
            _status = root.Q<Label>("status");
            _hint = root.Q<Label>("hint");
            _resultTitle = root.Q<Label>("result-title");
            _resultText = root.Q<Label>("result-text");

            _wait = Bind("btn-wait", () => Wait?.Invoke());
            _endLoop = Bind("btn-end-loop", () => EndLoop?.Invoke());
            _undo = Bind("btn-undo", () => Undo?.Invoke());
            _redo = Bind("btn-redo", () => Redo?.Invoke());
            _restartLoop = Bind("btn-restart-loop", () => RestartLoop?.Invoke());
            Bind("btn-restart-level", () => RestartLevel?.Invoke());
            Bind("btn-menu", () => OpenMenu?.Invoke());
            Bind("btn-quit", () => Quit?.Invoke());
            _resultPrimary = Bind("btn-result-primary", () => ResultPrimary?.Invoke());
            _resultSecondary = Bind("btn-result-secondary", () => ResultSecondary?.Invoke());
            Bind("btn-result-menu", () => ResultMenu?.Invoke());

            // Les boutons ne doivent pas garder le focus clavier (Espace / Entrée sont des raccourcis du jeu).
            root.Query<Button>().ForEach(b => b.focusable = false);

            SetVisible(_hud, false);
            SetVisible(_result, false);
        }

        private Button Bind(string name, Action onClick)
        {
            var b = _root.Q<Button>(name);
            b.clicked += onClick;
            return b;
        }

        private static void SetVisible(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);

        public bool IsPointerOverUI(Vector2 screenPosition)
        {
            IPanel panel = _root.panel;
            if (panel == null) return false;
            Vector2 p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            VisualElement picked = panel.Pick(p);
            return picked != null && picked != _root;
        }

        // Zone de l'écran laissée libre pour le plateau, en coordonnées viewport (0..1, origine en bas à gauche).
        public Rect BoardViewport()
        {
            Rect root = _root.worldBound;
            if (root.width <= 0f || root.height <= 0f) return new Rect(0f, 0.3f, 0.78f, 0.6f);
            float right = _root.Q("side-panel").worldBound.xMin / root.width;
            float bottom = 1f - _root.Q("timeline-panel").worldBound.yMin / root.height;
            float top = 1f - _root.Q("top-bar").worldBound.yMax / root.height;
            return Rect.MinMaxRect(0f, bottom, right, top);
        }

        // ------------------------------------------------------------------ menu

        public void ShowMenu(IList<string> titles, int unlocked, ICollection<int> completed)
        {
            _levelList.Clear();
            for (int i = 0; i < titles.Count; i++)
            {
                int index = i;
                var b = new Button(() => LevelChosen?.Invoke(index)) { text = (i + 1) + ".  " + titles[i], focusable = false };
                b.AddToClassList("level-button");
                if (completed.Contains(i)) b.AddToClassList("level-button--done");
                b.SetEnabled(i <= unlocked);
                _levelList.Add(b);
            }
            SetVisible(_menu, true);
            SetVisible(_hud, false);
            SetVisible(_result, false);
        }

        public void ShowGame()
        {
            SetVisible(_menu, false);
            SetVisible(_hud, true);
            SetVisible(_result, false);
        }

        public bool MenuVisible => !_menu.ClassListContains("hidden");
        public bool ResultVisible => !_result.ClassListContains("hidden");

        public void ShowResult(string title, string text, string primary, string secondary)
        {
            _resultTitle.text = title;
            _resultText.text = text;
            _resultPrimary.text = primary;
            _resultSecondary.text = secondary;
            SetVisible(_resultSecondary, secondary != null);
            SetVisible(_result, true);
        }

        public void HideResult() => SetVisible(_result, false);

        // ------------------------------------------------------------------ partie

        public void SetLevel(LevelDef level)
        {
            _title.text = level.Title;
            _objective.text = level.ExitGoal == 1
                ? "Objectif : amener un personnage sur la sortie"
                : "Objectif : amener " + level.ExitGoal + " personnages sur les sorties en même temps";
            _hint.text = level.Hint;
        }

        public void Refresh(Puzzle puzzle, string status)
        {
            LevelDef level = puzzle.Level;
            int cur = puzzle.CurrentLoop;
            CharacterType type = level.Roster[cur];

            _turn.text = Mathf.Min(puzzle.State.Turn + 1, level.MaxTurns) + " / " + level.MaxTurns;
            _portrait.style.backgroundImage = new StyleBackground(Sprites.Get(CharacterInfo.SpriteName(type)));
            _name.text = CharacterInfo.Name(type);
            _name.style.color = Palette.Character(type);
            _loop.text = "Boucle " + (cur + 1) + " sur " + puzzle.CharacterCount;
            _ability.text = CharacterInfo.Description(type);
            _status.text = status;

            _wait.SetEnabled(puzzle.CanAct(CharAction.Wait));
            _endLoop.SetEnabled(puzzle.CanEndLoop);
            _undo.SetEnabled(puzzle.CanUndo);
            _redo.SetEnabled(puzzle.CanRedo);
            _restartLoop.SetEnabled(puzzle.Recording(cur).Count > 0);

            BuildTimeline(puzzle);
        }

        private void BuildTimeline(Puzzle puzzle)
        {
            LevelDef level = puzzle.Level;
            int now = puzzle.State.Turn;
            int cur = puzzle.CurrentLoop;
            _timeline.Clear();

            var header = Row("tl-header");
            var corner = new VisualElement();
            corner.AddToClassList("tl-name");
            header.Add(corner);
            for (int t = 0; t < level.MaxTurns; t++)
            {
                var l = new Label((t + 1).ToString());
                l.AddToClassList("tl-turn");
                if (t == now) l.AddToClassList("tl-turn--current");
                header.Add(l);
            }
            _timeline.Add(header);

            for (int k = 0; k < puzzle.CharacterCount; k++)
            {
                var row = Row(k == cur ? "tl-row--active" : (k > cur ? "tl-row--waiting" : null));
                var name = new VisualElement();
                name.AddToClassList("tl-name");
                var portrait = new VisualElement();
                portrait.AddToClassList("tl-portrait");
                portrait.style.backgroundImage = new StyleBackground(Sprites.Get(CharacterInfo.SpriteName(level.Roster[k])));
                name.Add(portrait);
                var label = new Label(CharacterInfo.Name(level.Roster[k]));
                label.AddToClassList("tl-name-label");
                label.style.color = Palette.Character(level.Roster[k]);
                name.Add(label);
                row.Add(name);

                IReadOnlyList<CharAction> rec = puzzle.Recording(k);
                for (int t = 0; t < level.MaxTurns; t++)
                    row.Add(Cell(puzzle, k, t, rec, now, cur));
                _timeline.Add(row);
            }
        }

        private static VisualElement Row(string extraClass)
        {
            var row = new VisualElement();
            row.AddToClassList("tl-row");
            if (extraClass != null) row.AddToClassList(extraClass);
            return row;
        }

        private static VisualElement Cell(Puzzle puzzle, int k, int t, IReadOnlyList<CharAction> rec, int now, int cur)
        {
            var cell = new VisualElement();
            cell.AddToClassList("tl-cell");
            if (t == now) cell.AddToClassList(k == cur ? "tl-cell--cursor" : "tl-cell--now");
            if (k > cur) return cell;

            Sprite icon = null;
            if (t < rec.Count)
            {
                icon = Sprites.Action(rec[t]);
                cell.AddToClassList(t < now ? "tl-cell--done" : "tl-cell--planned");
            }
            else if (k < cur)
            {
                cell.AddToClassList("tl-cell--idle");
            }

            if (t < now && k < cur)
            {
                ActionResult r = puzzle.ResultAt(k, t);
                if (r == ActionResult.Blocked)
                {
                    cell.AddToClassList("tl-cell--blocked");
                }
                else if (r == ActionResult.None && puzzle.Timeline[t].Characters[k].Captured)
                {
                    cell.AddToClassList("tl-cell--captured");
                    icon = Sprites.Get("icon_captured");
                }
            }

            if (icon != null)
            {
                var img = new VisualElement();
                img.AddToClassList("tl-icon");
                img.style.backgroundImage = new StyleBackground(icon);
                cell.Add(img);
            }
            return cell;
        }
    }
}
