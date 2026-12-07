#nullable enable
using System;
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.Core;
using ZombieGame.Core.Roster;

namespace ZombieGame.UI
{
    /// <summary>
    /// Making somebody up: a name, six numbers, a trait, a past and a figure that changes.
    /// </summary>
    /// <remarks>
    /// The other half of the menu. The cards offer people who were drawn; this offers a
    /// character the player decides on, PROJECT.md §3.1 and §3.2.
    /// No gameplay type knows this class exists: it writes a sheet into
    /// <see cref="CharacterCreation"/> and the zone reads that for itself. Taking this one
    /// clears the roster choice, because a run cannot start as two people.
    /// Every change unsays "this is me" — the player is back to looking and has to agree again.
    /// Without that, a sheet taken early and then edited would walk into the run as a character
    /// nobody ever confirmed.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class CharacterCreatorPresenter : MonoBehaviour
    {
        [Tooltip("Every part the game has.")]
        [SerializeField]
        private CharacterWardrobe? _wardrobe;

        [Tooltip("The rules, the traits and the pasts.")]
        [SerializeField]
        private CreationCatalogue? _catalogue;

        [Tooltip("The three layers of the preview, legs first.")]
        [SerializeField]
        private Image[] _preview = Array.Empty<Image>();

        [Tooltip("One row per layer, in the same order as the preview.")]
        [SerializeField]
        private CharacterPartRow[] _rows = Array.Empty<CharacterPartRow>();

        [Tooltip("What the player types their name into.")]
        [SerializeField]
        private InputField? _name;

        [Tooltip("One row per attribute, in the order they are shown.")]
        [SerializeField]
        private AttributeRow[] _attributes = Array.Empty<AttributeRow>();

        [Tooltip("How many points are still unspent.")]
        [SerializeField]
        private Text? _points;

        [Tooltip("What the six numbers and the trait add up to, in plain percentages.")]
        [SerializeField]
        private Text? _effects;

        [Tooltip("The trait picker.")]
        [SerializeField]
        private PickerRow? _trait;

        [Tooltip("The past picker.")]
        [SerializeField]
        private PickerRow? _background;

        [Tooltip("Rolls a whole person at once.")]
        [SerializeField]
        private Button? _surprise;

        [Tooltip("Takes this character into the run.")]
        [SerializeField]
        private Button? _use;

        [Tooltip("Says whether the run will start as this one or as a card.")]
        [SerializeField]
        private Text? _taken;

        private CharacterCreator _creator = null!;
        private CharacterCreation? _creation;
        private int _rolls;

        /// <summary>Who is on the stand right now.</summary>
        public CharacterBuild Build => _creator.Build;

        /// <summary>The whole of who is on the stand right now.</summary>
        public CharacterSheet Sheet => _creator.Sheet;

        /// <summary>How many points are still unspent.</summary>
        public int PointsLeft => _creator.PointsLeft;

        /// <summary>True once the player has said this is who they are.</summary>
        public bool Taken => _creation is { HasBuild: true };

        private void Awake()
        {
            _creator = new CharacterCreator(_wardrobe, _catalogue);

            // The menu can be opened on its own in the editor, with no Boot behind it. Then
            // the sheet has nowhere to live, so it lives here for as long as the menu does.
            if (!GameServices.TryGet(out _creation) || _creation is null)
            {
                _creation = new CharacterCreation();
            }

            // Handed over as this screen comes up, which is before anything on the menu can ask
            // for a saved game. A character read back out of a save file arrives as a sheet and
            // no more; without the catalogue there is nothing to work out what it is worth.
            _creation.Knows(_catalogue);

            foreach (CharacterPartRow row in _rows)
            {
                if (row == null)
                {
                    continue;
                }

                // Captured per row: the click event does not say which button it came from.
                CharacterPartKind kind = row.Kind;
                row.Back?.onClick.AddListener(() => Cycle(kind, -1));
                row.Forward?.onClick.AddListener(() => Cycle(kind, 1));
            }

            foreach (AttributeRow row in _attributes)
            {
                if (row == null)
                {
                    continue;
                }

                CharacterAttribute attribute = row.Attribute;
                row.Less?.onClick.AddListener(() => Move(attribute, -1));
                row.More?.onClick.AddListener(() => Move(attribute, 1));
            }

            if (_trait != null)
            {
                _trait.Headed("TRAIT");
                _trait.Back?.onClick.AddListener(() => CycleTrait(-1));
                _trait.Forward?.onClick.AddListener(() => CycleTrait(1));
            }

            if (_background != null)
            {
                _background.Headed("BACKGROUND");
                _background.Back?.onClick.AddListener(() => CycleBackground(-1));
                _background.Forward?.onClick.AddListener(() => CycleBackground(1));
            }

            if (_name != null)
            {
                _name.characterLimit = _creator.Rules == null ? 16 : _creator.Rules.NameLimit;
                _name.onValueChanged.AddListener(Rename);
            }

            _surprise?.onClick.AddListener(Surprise);
            _use?.onClick.AddListener(Use);

            Draw();
        }

        private void OnDestroy()
        {
            foreach (CharacterPartRow row in _rows)
            {
                if (row != null)
                {
                    row.Back?.onClick.RemoveAllListeners();
                    row.Forward?.onClick.RemoveAllListeners();
                }
            }

            foreach (AttributeRow row in _attributes)
            {
                if (row != null)
                {
                    row.Less?.onClick.RemoveAllListeners();
                    row.More?.onClick.RemoveAllListeners();
                }
            }

            if (_trait != null)
            {
                _trait.Back?.onClick.RemoveAllListeners();
                _trait.Forward?.onClick.RemoveAllListeners();
            }

            if (_background != null)
            {
                _background.Back?.onClick.RemoveAllListeners();
                _background.Forward?.onClick.RemoveAllListeners();
            }

            _name?.onValueChanged.RemoveAllListeners();
            _surprise?.onClick.RemoveAllListeners();
            _use?.onClick.RemoveAllListeners();
        }

        /// <summary>Moves one layer along, wrapping round at the end.</summary>
        public void Cycle(CharacterPartKind kind, int step)
        {
            _creator.Cycle(kind, step);
            Changed();
        }

        /// <summary>Spends or takes back a point.</summary>
        public void Move(CharacterAttribute attribute, int step)
        {
            if (_creator.Move(attribute, step))
            {
                Changed();
            }
        }

        /// <summary>Moves to the next trait.</summary>
        public void CycleTrait(int step)
        {
            _creator.CycleTrait(step);
            Changed();
        }

        /// <summary>Moves to the next past.</summary>
        public void CycleBackground(int step)
        {
            _creator.CycleBackground(step);
            Changed();
        }

        /// <summary>Takes the name the player typed.</summary>
        public void Rename(string name)
        {
            _creator.Rename(name);
            Changed();
        }

        /// <summary>Rolls a whole person: look, trait, past and numbers.</summary>
        public void Surprise()
        {
            // Counted rather than taken from the clock: the same sequence of presses makes the
            // same sequence of people, which is what lets a test press it.
            _creator.Surprise(++_rolls);
            Changed();
        }

        /// <summary>Takes this character into the run, and drops whichever card was picked.</summary>
        public void Use()
        {
            if (_creation is null || _creator.Build.IsEmpty)
            {
                return;
            }

            _creation.Make(_creator.Sheet, _catalogue);

            // A run cannot start as two people. The roster's own presenter refuses to start
            // without a pick, so the pick is cleared here rather than fought over there.
            if (GameServices.TryGet(out CharacterSelection? selection) && selection is not null)
            {
                selection.Clear();
            }

            Draw();
        }

        private void Changed()
        {
            _creation?.Clear();
            Draw();
        }

        private void Draw()
        {
            foreach (CharacterPartRow row in _rows)
            {
                if (row != null)
                {
                    row.Show(_creator.Wearing(row.Kind));
                }
            }

            for (int i = 0; i < _preview.Length; i++)
            {
                Image? on = _preview[i];
                if (on == null)
                {
                    continue;
                }

                CharacterPart? part = _creator.Wearing((CharacterPartKind)i);
                Sprite? pose = part == null || part.Front.Length == 0 ? null : part.Front[0];
                on.sprite = pose;
                on.enabled = pose != null;
            }

            DrawNumbers();
            DrawPicks();

            if (_taken != null)
            {
                // On its own screen the old "or make your own" says nothing: what the player
                // needs to know here is whether this character is the one the run will start
                // as, or whether they are still only looking at them.
                _taken.text = Taken ? "THIS IS YOU" : "NOT TAKEN YET";
            }
        }

        private void DrawNumbers()
        {
            CreationRules? rules = _creator.Rules;
            AttributeSpread spread = _creator.Attributes;
            AttributeSpread played = _creator.Played;

            foreach (AttributeRow row in _attributes)
            {
                if (row == null)
                {
                    continue;
                }

                // Shown as it will be played, so the lean a past leaves is visible while the
                // player is still deciding whether that past is the one they want.
                row.Show(
                    played.Get(row.Attribute),
                    rules == null || rules.CanMove(spread, row.Attribute, 1),
                    rules == null || rules.CanMove(spread, row.Attribute, -1));
            }

            if (_points != null)
            {
                _points.text = $"POINTS LEFT  {_creator.PointsLeft}";
            }

            DrawEffects();
        }

        /// <summary>
        /// What this character is actually worth, as a percentage of an ordinary one.
        /// </summary>
        /// <remarks>
        /// The one line on this screen that answers "what did any of that do?". Without it the
        /// player is spending twenty points and picking a trait on the strength of two
        /// sentences of flavour, which is how a character sheet ends up feeling decorative.
        /// Worked out from the same curve the game plays with, so the number here is the number
        /// in the zone and not a second guess at it.
        /// </remarks>
        private void DrawEffects()
        {
            if (_effects == null)
            {
                return;
            }

            if (_catalogue == null)
            {
                _effects.text = string.Empty;
                return;
            }

            _effects.text = Knacks.Line(_catalogue.AptitudeFor(_creator.Sheet));
        }

        private void DrawPicks()
        {
            if (_trait != null)
            {
                TraitDefinition? trait = _creator.PickedTrait;
                _trait.Show(
                    trait == null ? null : trait.DisplayName,
                    trait == null ? null : trait.Upside,
                    trait == null ? null : trait.Downside);
            }

            if (_background != null)
            {
                BackgroundDefinition? past = _creator.PickedBackground;
                _background.Show(
                    past == null ? null : past.DisplayName,
                    past == null ? null : past.SkillLine,
                    past == null ? null : past.Passive);
            }
        }
    }
}
