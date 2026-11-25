#nullable enable
using UnityEngine;
using UnityEngine.UI;

namespace ZombieGame.UI
{
    /// <summary>
    /// One button opens a panel, another closes it.
    /// </summary>
    /// <remarks>
    /// The menu has more to say than fits on one screen, and a creator squeezed in beside the
    /// roster cards would be a row of numbers nobody can read. A second screen over the first
    /// is the cheapest honest answer: no scene load, nothing to keep in step, and the menu
    /// behind it is still exactly where it was when the player comes back.
    /// A view with no opinion about what is on the panel, so it can do this again elsewhere.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PanelToggle : MonoBehaviour
    {
        [Tooltip("What is shown and hidden.")]
        [SerializeField]
        private GameObject? _panel;

        [Tooltip("What opens it.")]
        [SerializeField]
        private Button? _open;

        [Tooltip("What closes it.")]
        [SerializeField]
        private Button? _close;

        [Tooltip("Whether it starts open.")]
        [SerializeField]
        private bool _openAtStart;

        /// <summary>True while the panel is up.</summary>
        public bool IsOpen => _panel != null && _panel.activeSelf;

        private void Awake()
        {
            _open?.onClick.AddListener(Open);
            _close?.onClick.AddListener(Close);
            Show(_openAtStart);
        }

        private void OnDestroy()
        {
            _open?.onClick.RemoveAllListeners();
            _close?.onClick.RemoveAllListeners();
        }

        /// <summary>Puts the panel up.</summary>
        public void Open() => Show(true);

        /// <summary>Takes the panel away.</summary>
        public void Close() => Show(false);

        private void Show(bool open)
        {
            if (_panel != null)
            {
                _panel.SetActive(open);
            }
        }
    }
}
