#nullable enable
using UnityEngine;
using ZombieGame.Core;
using ZombieGame.Core.Config;

namespace ZombieGame.Economy
{
    /// <summary>
    /// The colony's stores as they exist in a scene: filled at the start, and findable.
    /// </summary>
    /// <remarks>
    /// The ledger itself is plain C# and knows nothing about scenes. This is the one object
    /// that starts it off and hands it to whoever needs it — the build placer now, the farms
    /// and the canteen later, none of which should have to go looking for a transform.
    /// What a colony starts with is a balance number and lives in the config, not here.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class ColonyStockpile : MonoBehaviour
    {
        [Tooltip("Where the starting amounts come from.")]
        [SerializeField]
        private BalanceConfig? _balance;

        /// <summary>The stores. Built in Awake and the same object for the scene's life.</summary>
        public Stockpile Stockpile { get; private set; } = null!;

        private void Awake()
        {
            // Compared with Unity's own operator: an unassigned serialized reference is a live
            // wrapper around nothing, not a C# null.
            if (_balance == null)
            {
                Debug.LogWarning($"[Stores] {name} has no BalanceConfig; using the defaults.");
                _balance = BalanceConfig.CreateDefault();
            }

            // A run already under way owns the ledger, and it is the same one the squad spent
            // out of yesterday. Only a colony with no run behind it — the base scene opened on
            // its own — gets a fresh set of stores.
            ColonyLedger? run = GameServices.TryGet(out ColonyLedger? held) ? held : null;
            bool opening = run is null || !run.Opened;
            Stockpile = run is null ? new Stockpile() : run.Stores;

            if (opening)
            {
                Stockpile.Set(ResourceKind.Materials, _balance.StartingMaterials);
                Stockpile.Set(ResourceKind.Food, _balance.StartingFood);
                Stockpile.Set(ResourceKind.Water, _balance.StartingWater);
                Stockpile.Set(ResourceKind.Fuel, _balance.StartingFuel);
                Stockpile.Set(ResourceKind.Medicine, _balance.StartingMedicine);
            Stockpile.Set(ResourceKind.Rounds, _balance.StartingRounds);
                run?.Open();
            }

            // Replace rather than Register: coming back to the base would otherwise find a
            // locator that already holds the stores from last time.
            GameServices.Replace(Stockpile);
        }

        private void OnDestroy()
        {
            // The stores outlive this scene whenever a run holds them, and the squad spends
            // fuel somewhere the base is not: on the map. Taking them out of the locator here is
            // what left DRIVE OUT greyed out at every place in Europe, under a panel reading
            // IN THE YARD 0 — the ledger still had the fuel, and nothing could find it.
            // A base opened on its own made its own stores, and those do go with the scene.
            if (GameServices.TryGet(out ColonyLedger? run) && run is not null
                && ReferenceEquals(run.Stores, Stockpile))
            {
                return;
            }

            GameServices.Unregister<Stockpile>();
        }
    }
}
