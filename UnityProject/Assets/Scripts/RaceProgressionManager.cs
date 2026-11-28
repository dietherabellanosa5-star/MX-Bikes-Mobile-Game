using System;
using UnityEngine;
using UnityEngine.UI;

namespace MXBikesMobile
{
    /// <summary>Race loop: gate order, lap counting, finish state and simple HUD binding.</summary>
    public sealed class RaceProgressionManager : MonoBehaviour
    {
        public enum RaceState { Ready, Countdown, Racing, Finished }
        [Serializable] public class RaceRules
        {
            [Min(1)] public int laps = 3;
            [Min(1)] public int gatesPerLap = 4;
            [Min(0f)] public float countdownSeconds = 3f;
            [Min(0f)] public float wrongWayGraceSeconds = 2f;
        }

        public RaceRules rules = new RaceRules();
        public RaceState State { get; private set; } = RaceState.Ready;
        public int CurrentLap { get; private set; } = 1;
        public int NextGate { get; private set; }
        public float RaceTime { get; private set; }
        public float CountdownRemaining { get; private set; }
        public Text lapLabel, timerLabel, statusLabel;
        public event Action OnRaceStarted;
        public event Action OnRaceFinished;

        void Start() { BeginCountdown(); }

        public void BeginCountdown()
        {
            CurrentLap = 1; NextGate = 0; RaceTime = 0f;
            CountdownRemaining = rules.countdownSeconds;
            State = CountdownRemaining > 0f ? RaceState.Countdown : RaceState.Racing;
            RefreshHud();
            if (State == RaceState.Racing) OnRaceStarted?.Invoke();
        }

        void Update()
        {
            if (State == RaceState.Countdown)
            {
                CountdownRemaining -= Time.deltaTime;
                if (CountdownRemaining <= 0f)
                {
                    State = RaceState.Racing;
                    OnRaceStarted?.Invoke();
                }
            }
            else if (State == RaceState.Racing) RaceTime += Time.deltaTime;
            RefreshHud();
        }

        /// <summary>Called by ordered track gate triggers when the player crosses them.</summary>
        public void RegisterGate(int gateIndex)
        {
            if (State != RaceState.Racing || gateIndex != NextGate) return;
            NextGate++;
            if (NextGate >= Mathf.Max(1, rules.gatesPerLap))
            {
                NextGate = 0;
                CurrentLap++;
                if (CurrentLap > Mathf.Max(1, rules.laps))
                {
                    State = RaceState.Finished;
                    OnRaceFinished?.Invoke();
                }
            }
            RefreshHud();
        }

        public void ResetRace() => BeginCountdown();

        void RefreshHud()
        {
            if (lapLabel) lapLabel.text = State == RaceState.Finished ? "FINISH" : $"LAP {Mathf.Min(CurrentLap, rules.laps)} / {rules.laps}";
            if (timerLabel) timerLabel.text = TimeSpan.FromSeconds(RaceTime).ToString(@"mm\:ss\.ff");
            if (statusLabel)
            {
                if (State == RaceState.Countdown) statusLabel.text = Mathf.CeilToInt(Mathf.Max(0f, CountdownRemaining)).ToString();
                else if (State == RaceState.Racing) statusLabel.text = "RACE";
                else if (State == RaceState.Finished) statusLabel.text = "FINISHED";
                else statusLabel.text = "READY";
            }
        }
    }

    /// <summary>Place on a trigger collider at each track gate; set its ordered index.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RaceGate : MonoBehaviour
    {
        public RaceProgressionManager race;
        [Min(0)] public int gateIndex;
        void Reset() { GetComponent<Collider>().isTrigger = true; }
        void OnTriggerEnter(Collider other)
        {
            if (!race) return;
            if (other.GetComponentInParent<MotorcyclePhysicsController>())
                race.RegisterGate(gateIndex);
        }
    }
}
