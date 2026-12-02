#nullable enable
using UnityEngine;
using UnityEngine.UI;
using ZombieGame.World;

namespace ZombieGame.UI
{
    /// <summary>
    /// One pin on the map: a marker you can click and the name under it.
    /// </summary>
    /// <remarks>
    /// A view and nothing else. It is told what it is showing and whether it is picked; it
    /// never asks the atlas anything, so a test can press a pin with no map behind it.
    /// Every pin carries its name. That only works because pins are never drawn over the whole
    /// of Europe — a continent at fifteen km to the pixel puts seven names in one smear — but
    /// over one region, magnified enough for the names to have room.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class WorldNodeView : MonoBehaviour
    {
        [Tooltip("The dot.")]
        [SerializeField]
        private Image? _dot;

        [Tooltip("The name beside it.")]
        [SerializeField]
        private Text? _label;

        [Tooltip("The whole pin is the button.")]
        [SerializeField]
        private Button? _button;

        [Tooltip("The place this pin stands for.")]
        [SerializeField]
        private NodeDefinition? _node;

        /// <summary>What this pin stands for.</summary>
        public NodeDefinition? Node => _node;

        /// <summary>The whole pin is the button.</summary>
        public Button? Button => _button;

        /// <summary>The name as written, for a test reading the map.</summary>
        public string LabelText => _label == null ? string.Empty : _label.text;

        /// <summary>True while the name is on screen.</summary>
        public bool Named => _label != null && _label.enabled;

        /// <summary>True while the dot is drawn as the one picked.</summary>
        public bool Picked { get; private set; }

        /// <summary>Writes the name of the place this pin is already hung on.</summary>
        public void Show()
        {
            if (_label != null)
            {
                _label.text = _node == null
                    ? string.Empty
                    : _node.DisplayName.ToUpperInvariant();
            }
        }

        /// <summary>
        /// Draws the pin as picked, as reachable, or as somewhere out of reach.
        /// </summary>
        /// <remarks>
        /// Out of reach is drawn dim rather than hidden: a map that only shows what the colony
        /// can already do is a list, and the point of a map is to see what is further out.
        /// </remarks>
        public void Draw(bool picked, bool reachable, Color tint, Color dim, Color chosen)
        {
            Picked = picked;
            if (_dot != null)
            {
                _dot.color = picked ? chosen : reachable ? tint : dim;
            }

            if (_label != null)
            {
                _label.color = picked ? chosen : reachable ? tint : dim;
            }
        }
    }
}
