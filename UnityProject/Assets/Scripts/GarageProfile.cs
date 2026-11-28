using System;
using UnityEngine;

namespace MXBikesMobile
{
    [Serializable]
    public sealed class BikeSetup
    {
        public string bikeId = "mx250";
        public string displayName = "250 MX";
        public int paintIndex;
        public int graphicsIndex;
        public int suspensionPreset = 1;
        public int gearingPreset = 1;
        public float frontBrakeBias = 0.5f;
        public float steeringResponse = 1f;
    }

    [Serializable]
    public sealed class GarageSaveData
    {
        public int schemaVersion = 1;
        public string selectedBikeId = "mx250";
        public int credits;
        public BikeSetup[] setups = { new BikeSetup() };
    }

    /// <summary>Versioned local garage save. Cosmetic unlocks are stored locally for offline play.</summary>
    public sealed class GarageProfile : MonoBehaviour
    {
        const string SaveKey = "MXBikesMobile.Garage.v1";
        public GarageSaveData Data { get; private set; } = new GarageSaveData();
        public event Action OnGarageChanged;

        void Awake()
        {
            Load();
        }

        public void SelectBike(string bikeId)
        {
            if (string.IsNullOrWhiteSpace(bikeId)) return;
            Data.selectedBikeId = bikeId;
            EnsureSetup(bikeId);
            Save();
            OnGarageChanged?.Invoke();
        }

        public BikeSetup GetSelectedSetup()
        {
            return EnsureSetup(Data.selectedBikeId);
        }

        public void UpdateSelectedSetup(BikeSetup setup)
        {
            if (setup == null) return;
            int index = FindSetup(setup.bikeId);
            if (index < 0)
            {
                var old = Data.setups ?? Array.Empty<BikeSetup>();
                var expanded = new BikeSetup[old.Length + 1];
                Array.Copy(old, expanded, old.Length);
                expanded[old.Length] = setup;
                Data.setups = expanded;
            }
            else Data.setups[index] = setup;
            Save();
            OnGarageChanged?.Invoke();
        }

        public bool TrySpendCredits(int amount)
        {
            if (amount < 0 || Data.credits < amount) return false;
            Data.credits -= amount;
            Save();
            OnGarageChanged?.Invoke();
            return true;
        }

        public void AddCredits(int amount)
        {
            Data.credits = Mathf.Max(0, Data.credits + amount);
            Save();
            OnGarageChanged?.Invoke();
        }

        public void Save()
        {
            Data.schemaVersion = 1;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<GarageSaveData>(PlayerPrefs.GetString(SaveKey));
                    if (loaded != null && loaded.schemaVersion <= 1) Data = loaded;
                }
                catch (Exception e) { Debug.LogWarning("Garage save could not be read: " + e.Message); }
            }
            if (Data.setups == null) Data.setups = Array.Empty<BikeSetup>();
            EnsureSetup(Data.selectedBikeId);
        }

        BikeSetup EnsureSetup(string bikeId)
        {
            int index = FindSetup(bikeId);
            if (index >= 0) return Data.setups[index];
            var setup = new BikeSetup { bikeId = bikeId, displayName = bikeId };
            var old = Data.setups;
            var expanded = new BikeSetup[old.Length + 1];
            Array.Copy(old, expanded, old.Length);
            expanded[old.Length] = setup;
            Data.setups = expanded;
            return setup;
        }

        int FindSetup(string bikeId)
        {
            if (Data.setups == null) return -1;
            for (int i = 0; i < Data.setups.Length; i++)
                if (Data.setups[i] != null && Data.setups[i].bikeId == bikeId) return i;
            return -1;
        }
    }
}
