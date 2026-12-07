#nullable enable
using UnityEngine;
using ZombieGame.Core.Clock;

namespace ZombieGame.Core.Config
{
    /// <summary>
    /// The tunable numbers that do not belong to any one piece of content. Designers edit the
    /// asset; code only ever reads it.
    /// </summary>
    /// <remarks>
    /// This is the home for values that would otherwise end up as constants in C#, which
    /// CLAUDE.md rules out. It starts with the clock and grows as systems arrive — wave formulas,
    /// noise weights and unlock thresholds all land here or in their own definition assets.
    /// </remarks>
    [CreateAssetMenu(menuName = "ZombieGame/Balance Config", fileName = "BalanceConfig")]
    public sealed class BalanceConfig : ScriptableObject
    {
        [Header("Time")]
        [Tooltip("Real-time seconds for a full in-game day while the squad is in a zone.")]
        [SerializeField]
        [Min(1f)]
        private float _secondsPerDay = 1440f;

        [Tooltip("Where a fresh day starts, 0 to 1. 0.25 is six in the morning.")]
        [SerializeField]
        [Range(0f, 0.999f)]
        private float _dayStartNormalized = 0.25f;

        [Header("Movement")]
        [Tooltip("How fast a character walks, in world units per second.")]
        [SerializeField]
        [Min(0.1f)]
        private float _walkSpeed = 3.5f;

        [Tooltip("What sprinting multiplies the walking speed by.")]
        [SerializeField]
        [Min(1f)]
        private float _sprintMultiplier = 1.8f;

        [Tooltip("How quickly a character reaches full speed, in units per second squared.")]
        [SerializeField]
        [Min(1f)]
        private float _acceleration = 40f;

        [Tooltip("What somebody pottering about with nothing to do multiplies walking speed by.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _strollSpeedFactor = 0.45f;

        [Tooltip("How long they stand about between two short walks, in seconds.")]
        [SerializeField]
        [Min(0f)]
        private float _strollPauseSeconds = 2.5f;

        [Tooltip("How long they keep heading for one spot before giving up on it, in seconds.")]
        [SerializeField]
        [Min(0.5f)]
        private float _strollPatienceSeconds = 6f;

        [Tooltip("How close to a spot counts as having got there, in world units.")]
        [SerializeField]
        [Min(0.05f)]
        private float _strollArriveDistance = 0.25f;

        [Tooltip(
            "What somebody on their way to a job multiplies walking speed by. Higher than "
            + "pottering: they have somewhere to be. PROJECT.md 4.2.2.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _toWorkSpeedFactor = 0.9f;

        [Tooltip(
            "How far off their post somebody can be pushed before they walk back, in world "
            + "units. Nobody is sent back for a nudge.")]
        [SerializeField]
        [Min(0.2f)]
        private float _postDriftDistance = 0.8f;

        [Header("Nights at the base")]
        [Tooltip("How many zombies walk in on the first night.")]
        [SerializeField]
        [Min(0)]
        private int _firstNightZombies = 3;

        [Tooltip("How many more come on each night after that.")]
        [SerializeField]
        [Min(0)]
        private int _zombiesPerNight = 2;

        [Tooltip("The most that ever come to one night.")]
        [SerializeField]
        [Min(1)]
        private int _mostZombiesPerNight = 40;

        [Tooltip("How far along the lane they are scattered as they walk in, in world units.")]
        [SerializeField]
        [Min(0.5f)]
        private float _laneSpread = 2f;

        [Tooltip("Food taken by each zombie still standing when the plot is overrun.")]
        [SerializeField]
        [Min(0)]
        private int _foodLostPerBreach = 3;

        [Tooltip("Materials wrecked by each zombie still standing when the plot is overrun.")]
        [SerializeField]
        [Min(0)]
        private int _materialsLostPerBreach = 2;

        [Tooltip("Hit points one zombie chews out of a wall it is pressed against, per second.")]
        [SerializeField]
        [Min(0f)]
        private float _wallChewPerSecond = 5f;

        [Tooltip("Materials to mend one hit point of a damaged structure. PROJECT.md 4.2.4.")]
        [SerializeField]
        [Min(0f)]
        private float _mendCostPerHitPoint = 0.2f;

        [Tooltip("Seconds between the shots of somebody posted on a watchtower.")]
        [SerializeField]
        [Min(0.05f)]
        private float _guardShotSeconds = 1.1f;

        [Tooltip("How much health the MC comes round with after going down. PROJECT.md 3.4.")]
        [SerializeField]
        [Range(0.05f, 1f)]
        private float _reviveFraction = 0.25f;

        [Header("Health")]
        [Tooltip("Full health for the squad. Roughly a dozen bites, so being surrounded is fatal and one mistake is not.")]
        [SerializeField]
        [Min(1f)]
        private float _survivorHealth = 100f;

        [Header("Stamina")]
        [Tooltip("Full stamina.")]
        [SerializeField]
        [Min(1f)]
        private float _staminaMax = 100f;

        [Tooltip("How fast stamina comes back, per second.")]
        [SerializeField]
        [Min(0f)]
        private float _staminaRegenPerSecond = 18f;

        [Tooltip("Seconds after spending before stamina starts coming back.")]
        [SerializeField]
        [Min(0f)]
        private float _staminaRegenDelay = 0.8f;

        [Tooltip("Stamina spent per second of sprinting.")]
        [SerializeField]
        [Min(0f)]
        private float _sprintStaminaPerSecond = 16f;

        [Header("Noise")]
        [Tooltip("How loud one walking step is. 1 is an ordinary noise.")]
        [SerializeField]
        [Min(0f)]
        private float _walkNoise = 0.4f;

        [Tooltip("How loud one sprinting step is. The price of getting away quickly.")]
        [SerializeField]
        [Min(0f)]
        private float _sprintNoise = 1.4f;

        [Tooltip("Seconds between steps at a walk.")]
        [SerializeField]
        [Min(0.05f)]
        private float _walkStepSeconds = 0.55f;

        [Tooltip("Seconds between steps at a sprint.")]
        [SerializeField]
        [Min(0.05f)]
        private float _sprintStepSeconds = 0.32f;

        [Header("Stealth")]
        [Tooltip("What crouching multiplies walking speed by.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _crouchSpeedFactor = 0.45f;

        [Tooltip("How loud one crouched step is. Walking is the yardstick at 1.")]
        [SerializeField]
        [Min(0f)]
        private float _crouchNoise = 0.1f;

        [Tooltip("Seconds between crouched steps.")]
        [SerializeField]
        [Min(0.05f)]
        private float _crouchStepSeconds = 0.9f;

        [Tooltip("What crouching multiplies a zombie's view distance by. Lower is harder to see.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _crouchVisibility = 0.45f;

        [Tooltip("How far a silent takedown reaches, in world units.")]
        [SerializeField]
        [Min(0.1f)]
        private float _takedownReach = 0.95f;

        [Tooltip("How far round the back of a zombie counts as behind it, in degrees either way.")]
        [SerializeField]
        [Range(10f, 180f)]
        private float _takedownBehindDegrees = 75f;

        [Tooltip("Stamina one takedown costs. It is quiet, not free.")]
        [SerializeField]
        [Min(0f)]
        private float _takedownStamina = 14f;

        [Tooltip("How loud a takedown is. Far below a swing, but not nothing.")]
        [SerializeField]
        [Min(0f)]
        private float _takedownNoise = 0.3f;

        [Header("Gait")]
        [Tooltip("How far one footfall carries a zombie, in world units. Zero stops the bobbing.")]
        [SerializeField]
        [Min(0f)]
        private float _hordeStride = 0.55f;

        [Tooltip("How far a walking body lifts between footfalls, in world units.")]
        [SerializeField]
        [Min(0f)]
        private float _gaitBob = 0.031f;

        [Tooltip("How far a walking body rocks towards the planted foot, in degrees.")]
        [SerializeField]
        [Range(0f, 15f)]
        private float _gaitLean = 2.5f;

        [Header("Colony stores")]
        // Enough for the opening list — a barracks, a farm and a well come to 110 — and enough
        // left over for a stretch of fence and a gate before the first wave. A colony that has
        // to raid before it can put up the buildings its own objectives ask for spends its first
        // hour counting rather than deciding.
        [Tooltip("Salvage a colony starts with. The opening objectives, and a little fence.")]
        [SerializeField]
        [Min(0)]
        private int _startingMaterials = 200;

        [Tooltip("Food a colony starts with. A few days for the people already on the plot.")]
        [SerializeField]
        [Min(0)]
        private int _startingFood = 60;

        [Tooltip("Water a colony starts with.")]
        [SerializeField]
        [Min(0)]
        private int _startingWater = 60;

        [Tooltip("Fuel a colony starts with. Scarce on purpose, but good for a few trips.")]
        [SerializeField]
        [Min(0)]
        private int _startingFuel = 30;

        [Tooltip("Medicine a colony starts with. Enough to patch up one bad day, not two.")]
        [SerializeField]
        [Min(0)]
        private int _startingMedicine = 8;

        [Tooltip("Rounds a colony starts with. Three magazines: enough to learn what a shot costs.")]
        [SerializeField]
        [Min(0)]
        private int _startingRounds = 36;

        [Header("Wounds and medicine")]

        // PROJECT.md 4.3. Resting alone is deliberately slower than a raid hurts: a colony that
        // sleeps its way back to full is a colony for which the heat meter never sent a bill.
        [Tooltip("Health the MC mends by resting, per day at the base.")]
        [SerializeField]
        [Min(0f)]
        private float _restHealPerDay = 4f;

        [Tooltip("Health the MC mends on a day they are treated with medicine.")]
        [SerializeField]
        [Min(0f)]
        private float _treatedHealPerDay = 30f;

        [Tooltip("Medicine one day of treatment costs.")]
        [SerializeField]
        [Min(0)]
        private int _medicinePerTreatment = 2;

        [Tooltip("How many doses of medicine the squad packs when it drives out, if the stores allow.")]
        [SerializeField]
        [Min(0)]
        private int _medkitsPacked = 2;

        [Tooltip("Health one medkit mends in the field.")]
        [SerializeField]
        [Min(1f)]
        private float _medkitHeals = 35f;

        [Header("Ammunition")]

        // PROJECT.md 4.3. The cap is what a person can sensibly carry rather than what the
        // stores hold: a colony sitting on four hundred rounds should not be able to send one
        // squad out with all of them, because then the store is a number and not a constraint.
        [Tooltip("The most rounds the squad packs when it drives out, if the stores allow.")]
        [SerializeField]
        [Min(0)]
        private int _roundsPacked = 48;

        [Tooltip("How long using one takes. Long enough to be the wrong moment.")]
        [SerializeField]
        [Min(0.1f)]
        private float _medkitSeconds = 2f;

        [Tooltip("How loud using one is. Quieter than a shot, louder than nothing.")]
        [SerializeField]
        [Min(0f)]
        private float _medkitNoise = 0.6f;

        [Header("Companions")]
        // PROJECT.md §9. All distances are in world units, and one unit is one tile — so a
        // follow distance of three is "the next room", not "across the zone".
        [Tooltip("Past this far from the MC, the companion drops everything and catches up.")]
        [SerializeField]
        [Min(0.5f)]
        private float _companionFollowDistance = 3.2f;

        [Tooltip("Closer than this to the MC, the companion steps away. Keeps doorways clear.")]
        [SerializeField]
        [Min(0f)]
        private float _companionCrowdDistance = 1.1f;

        [Tooltip("Past this far from the MC, the companion runs. Loud, so it should be far.")]
        [SerializeField]
        [Min(1f)]
        private float _companionSprintDistance = 7f;

        [Tooltip("The furthest the companion will shoot at something.")]
        [SerializeField]
        [Min(1f)]
        private float _companionEngageRange = 6.5f;

        [Tooltip("Closer than this, the companion gives ground while shooting.")]
        [SerializeField]
        [Min(0f)]
        private float _companionBackOffRange = 1.8f;

        [Tooltip("How wide the cone behind the MC counts as the line of fire, degrees either side.")]
        [SerializeField]
        [Range(0f, 90f)]
        private float _companionLineOfFireDegrees = 22f;

        [Header("Colony")]
        [Tooltip("How many supplies the colony's opening objectives ask a raid to bring home.")]
        [SerializeField]
        [Min(0)]
        private int _firstRaidHaul = 10;

        [Tooltip("What one person eats in a day.")]
        [SerializeField]
        [Min(0)]
        private int _foodPerPersonPerDay = 2;

        [Tooltip("What share of everything paid comes back when a building is torn down.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _demolitionRefund = 0.5f;

        [Tooltip("What one person drinks in a day.")]
        [SerializeField]
        [Min(0)]
        private int _waterPerPersonPerDay = 1;

        [Header("Zone heat")]
        [Tooltip("How much of a full meter one ordinary noise adds.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _heatPerNoise = 0.035f;

        [Tooltip("How much heat a second of quiet takes off.")]
        [SerializeField]
        [Min(0f)]
        private float _heatDecayPerSecond = 0.03f;

        [Tooltip("Where the zone counts as having noticed, 0 to 1.")]
        [SerializeField]
        [Range(0.05f, 0.95f)]
        private float _heatStirredAt = 0.35f;

        [Tooltip("Where the zone counts as hunting, 0 to 1.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _heatHuntingAt = 0.6f;

        [Tooltip("How far the meter falls back below a threshold before the stage drops again.")]
        [SerializeField]
        [Range(0f, 0.3f)]
        private float _heatStageDrop = 0.06f;

        [Tooltip("How much faster heat falls away while the squad is hidden in scrub.")]
        [SerializeField]
        [Min(1f)]
        private float _heatCoverDecayFactor = 4f;

        [Tooltip("How many extra zombies wander in each time the zone escalates a stage.")]
        [SerializeField]
        [Min(0)]
        private int _heatSpawnsPerStage = 5;

        [Header("Crowds")]
        [Tooltip("How hard zombies standing in each other push apart, relative to walking speed.")]
        [SerializeField]
        [Min(0f)]
        private float _zombieSeparationStrength = 1.6f;

        [Tooltip(
            "Side length of one neighbour-search bucket, in world units. Must be at least as wide "
            + "as the widest zombie, or a neighbour can sit outside the cells that are searched.")]
        [SerializeField]
        [Min(0.1f)]
        private float _zombieCrowdCellSize = 1f;

        /// <summary>Real-time seconds for a full in-game day in a zone.</summary>
        public float SecondsPerDay => _secondsPerDay;

        /// <summary>Walking speed in world units per second.</summary>
        public float WalkSpeed => _walkSpeed;

        /// <summary>What sprinting multiplies walking speed by.</summary>
        public float SprintMultiplier => _sprintMultiplier;

        /// <summary>How quickly a character reaches full speed.</summary>
        public float Acceleration => _acceleration;

        /// <summary>How many zombies walk in on the first night at the base.</summary>
        public int FirstNightZombies => _firstNightZombies;

        /// <summary>How many more come on each night after that.</summary>
        public int ZombiesPerNight => _zombiesPerNight;

        /// <summary>The most that ever come to one night.</summary>
        public int MostZombiesPerNight => _mostZombiesPerNight;

        /// <summary>How far along the lane a wave is scattered as it walks in.</summary>
        public float LaneSpread => _laneSpread;

        /// <summary>Food each zombie still standing takes when the plot is overrun.</summary>
        public int FoodLostPerBreach => _foodLostPerBreach;

        /// <summary>Materials each zombie still standing wrecks when the plot is overrun.</summary>
        public int MaterialsLostPerBreach => _materialsLostPerBreach;

        /// <summary>How much health the MC comes round with after going down.</summary>
        /// <summary>
        /// Hit points one zombie chews out of a wall it is pressed against, per second.
        /// </summary>
        /// <remarks>
        /// Per second rather than per bite: a body shoving against a fence in a crowd of thirty
        /// is not taking turns, and a cooldown per zombie would make the wall's life depend on
        /// how the crowd happened to shuffle. Five a second means one zombie needs a quarter of
        /// a minute on a wooden fence and six of them get through it in two seconds, which is
        /// what makes a ring buy time rather than safety.
        /// </remarks>
        public float WallChewPerSecond => _wallChewPerSecond;

        /// <summary>Materials to mend one hit point of a damaged structure.</summary>
        public float MendCostPerHitPoint => _mendCostPerHitPoint;

        /// <summary>
        /// Seconds between the shots of somebody posted on a watchtower. PROJECT.md 4.2.4.
        /// </summary>
        /// <remarks>
        /// The guard's own rhythm rather than the gun's cooldown, and much slower than it. A
        /// pistol fires four times a second in the player's hands because the player is holding
        /// the trigger down and deciding when to stop; a survivor on a platform in the dark is
        /// picking targets, and a tower that put out the player's rate of fire for free would
        /// end the night by itself.
        /// </remarks>
        public float GuardShotSeconds => _guardShotSeconds;

        public float ReviveFraction => _reviveFraction;

        /// <summary>What pottering about multiplies walking speed by.</summary>
        public float StrollSpeedFactor => _strollSpeedFactor;

        /// <summary>How long somebody stands about between two short walks.</summary>
        public float StrollPauseSeconds => _strollPauseSeconds;

        /// <summary>How long they keep heading for one spot before giving up on it.</summary>
        public float StrollPatienceSeconds => _strollPatienceSeconds;

        /// <summary>How close to a spot counts as having got there.</summary>
        public float StrollArriveDistance => _strollArriveDistance;

        /// <summary>What walking to a job multiplies walking speed by.</summary>
        public float ToWorkSpeedFactor => _toWorkSpeedFactor;

        /// <summary>How far off their post somebody can be pushed before they walk back.</summary>
        public float PostDriftDistance => _postDriftDistance;

        /// <summary>How hard crowded zombies push each other apart.</summary>
        public float ZombieSeparationStrength => _zombieSeparationStrength;

        /// <summary>Stamina spent per second of sprinting.</summary>
        public float SprintStaminaPerSecond => _sprintStaminaPerSecond;

        /// <summary>Full stamina.</summary>
        public float StaminaMax => _staminaMax;

        /// <summary>Full health for a survivor, the MC included.</summary>
        public float SurvivorHealth => _survivorHealth;

        /// <summary>What crouching multiplies walking speed by.</summary>
        public float CrouchSpeedFactor => _crouchSpeedFactor;

        /// <summary>How loud one crouched step is.</summary>
        public float CrouchNoise => _crouchNoise;

        /// <summary>Seconds between crouched steps.</summary>
        public float CrouchStepSeconds => _crouchStepSeconds;

        /// <summary>What crouching multiplies a zombie's view distance by.</summary>
        public float CrouchVisibility => _crouchVisibility;

        /// <summary>How far a silent takedown reaches.</summary>
        public float TakedownReach => _takedownReach;

        /// <summary>How far round the back of a zombie counts as behind it.</summary>
        public float TakedownBehindDegrees => _takedownBehindDegrees;

        /// <summary>Stamina one takedown costs.</summary>
        public float TakedownStamina => _takedownStamina;

        /// <summary>How loud a takedown is.</summary>
        public float TakedownNoise => _takedownNoise;

        /// <summary>How fast stamina comes back, per second.</summary>
        public float StaminaRegenPerSecond => _staminaRegenPerSecond;

        /// <summary>Seconds after spending before stamina recovers.</summary>
        public float StaminaRegenDelay => _staminaRegenDelay;

        /// <summary>The point in the day a confirmed day jumps to.</summary>
        public float DayStartNormalized => _dayStartNormalized;

        /// <summary>Side length of one neighbour-search bucket for the crowd.</summary>
        public float ZombieCrowdCellSize => _zombieCrowdCellSize;

        /// <summary>How loud one walking step is.</summary>
        public float WalkNoise => _walkNoise;

        /// <summary>How loud one sprinting step is.</summary>
        public float SprintNoise => _sprintNoise;

        /// <summary>Seconds between steps at a walk.</summary>
        public float WalkStepSeconds => _walkStepSeconds;

        /// <summary>Seconds between steps at a sprint.</summary>
        public float SprintStepSeconds => _sprintStepSeconds;

        /// <summary>How many extra zombies arrive each time a zone escalates a stage.</summary>
        public int HeatSpawnsPerStage => _heatSpawnsPerStage;

        /// <summary>Builds the settings the <see cref="GameClock"/> runs on.</summary>
        public ClockSettings CreateClockSettings() => new(_secondsPerDay, _dayStartNormalized);

        /// <summary>How much of a full heat meter one ordinary noise adds.</summary>
        public float HeatPerNoise => _heatPerNoise;

        /// <summary>How much heat a second of quiet takes off.</summary>
        public float HeatDecayPerSecond => _heatDecayPerSecond;

        /// <summary>Where a zone counts as having noticed.</summary>
        public float HeatStirredAt => _heatStirredAt;

        /// <summary>Where a zone counts as hunting.</summary>
        public float HeatHuntingAt => _heatHuntingAt;

        /// <summary>How far heat falls back below a threshold before the stage drops.</summary>
        public float HeatStageDrop => _heatStageDrop;

        /// <summary>How far one footfall carries a zombie, in world units.</summary>
        public float HordeStride => _hordeStride;

        /// <summary>
        /// How far a walking body lifts between footfalls, in world units.
        /// </summary>
        /// <remarks>
        /// Two pixels, at the game's 64 pixels to the unit. Small enough that nobody notices it
        /// happening and large enough that its absence is what made every figure look like it
        /// was being slid across the floor.
        /// </remarks>
        public float GaitBob => _gaitBob;

        /// <summary>How far a walking body rocks towards the planted foot, in degrees.</summary>
        public float GaitLean => _gaitLean;

        /// <summary>
        /// What share of everything paid for a building comes back when it is torn down.
        /// </summary>
        /// <remarks>
        /// Not the sixty per cent of PROJECT.md 4.1: that is for moving house, where a colony
        /// takes a building apart carefully and carries it. Pulling one down to make room is a
        /// worse deal on purpose, so that where things are put down stays a decision.
        /// </remarks>
        public float DemolitionRefund => _demolitionRefund;

        /// <summary>What one person drinks in a day.</summary>
        public int WaterPerPersonPerDay => _waterPerPersonPerDay;

        /// <summary>What one person eats in a day.</summary>
        public int FoodPerPersonPerDay => _foodPerPersonPerDay;

        /// <summary>Salvage a colony starts with.</summary>
        public int StartingMaterials => _startingMaterials;

        /// <summary>Food a colony starts with.</summary>
        public int StartingFood => _startingFood;

        /// <summary>Water a colony starts with.</summary>
        public int StartingWater => _startingWater;

        /// <summary>Fuel a colony starts with.</summary>
        public int StartingFuel => _startingFuel;

        /// <summary>Medicine a colony starts with.</summary>
        public int StartingMedicine => _startingMedicine;

        /// <summary>Rounds a colony starts with.</summary>
        public int StartingRounds => _startingRounds;

        /// <summary>The most rounds the squad packs when it drives out.</summary>
        public int RoundsPacked => _roundsPacked;

        /// <summary>Past this far from the MC, the companion only catches up.</summary>
        public float CompanionFollowDistance => _companionFollowDistance;

        /// <summary>Closer than this to the MC, the companion steps away.</summary>
        public float CompanionCrowdDistance => _companionCrowdDistance;

        /// <summary>Past this far from the MC, the companion runs.</summary>
        public float CompanionSprintDistance => _companionSprintDistance;

        /// <summary>The furthest the companion shoots.</summary>
        public float CompanionEngageRange => _companionEngageRange;

        /// <summary>Closer than this, the companion gives ground.</summary>
        public float CompanionBackOffRange => _companionBackOffRange;

        /// <summary>Half-width of the cone that counts as the MC's line of fire, in degrees.</summary>
        public float CompanionLineOfFireDegrees => _companionLineOfFireDegrees;

        /// <summary>Health the MC mends by resting, per day at the base.</summary>
        public float RestHealPerDay => _restHealPerDay;

        /// <summary>Health the MC mends on a day they are treated with medicine.</summary>
        public float TreatedHealPerDay => _treatedHealPerDay;

        /// <summary>Medicine one day of treatment costs.</summary>
        public int MedicinePerTreatment => _medicinePerTreatment;

        /// <summary>How many medkits the squad packs when it drives out.</summary>
        public int MedkitsPacked => _medkitsPacked;

        /// <summary>Health one medkit mends in the field.</summary>
        public float MedkitHeals => _medkitHeals;

        /// <summary>How long using a medkit takes, in seconds.</summary>
        public float MedkitSeconds => _medkitSeconds;

        /// <summary>How loud using a medkit is.</summary>
        public float MedkitNoise => _medkitNoise;

        /// <summary>
        /// How many supplies the opening objectives ask a raid to bring home.
        /// </summary>
        /// <remarks>
        /// The same number the town run asks for, kept here rather than read off the mission
        /// asset: the base must not have to know which zone the squad went to in order to say
        /// whether the colony has done what it was asked.
        /// </remarks>
        public int FirstRaidHaul => _firstRaidHaul;

        /// <summary>How much faster a zone cools while the squad is out of sight in scrub.</summary>
        public float HeatCoverDecayFactor => _heatCoverDecayFactor;

        /// <summary>
        /// An unsaved config carrying the values declared above, for a component that was left
        /// without one.
        /// </summary>
        /// <remarks>
        /// This exists so that no system has to carry a second copy of the numbers as a fallback.
        /// CLAUDE.md rules out balance numbers in C#, and a constant written "just in case the
        /// asset is missing" is still a balance number in C# — one that silently disagrees with
        /// the asset the designer is tuning. Here there is one declaration, and a missing asset
        /// means the same values rather than different ones.
        /// </remarks>
        public static BalanceConfig CreateDefault()
        {
            BalanceConfig fallback = CreateInstance<BalanceConfig>();
            fallback.name = "BalanceConfig (fallback)";
            return fallback;
        }
    }
}
