using TaleWorlds.Library;

namespace DurabilityOverhaul.Missions
{
    /// <summary>ViewModel for in-mission durability HUD. Updated by MissionDurabilityHUDLogic.</summary>
    public class MissionDurabilityHUDVM : ViewModel
    {
        private string _durabilityText = "";
        private bool _isVisible;
        private string _helmetDurability = "";
        private string _shouldersDurability = "";
        private string _torsoDurability = "";
        private string _armsDurability = "";
        private string _legsDurability = "";
        private string _weaponDurability = "";
        private string _shieldDurability = "";
        private string _mountArmorDurability = "";
        private bool _isWeaponMelee = true;

        [DataSourceProperty]
        public string DurabilityText
        {
            get => _durabilityText;
            set
            {
                if (_durabilityText == value) return;
                _durabilityText = value ?? "";
                OnPropertyChangedWithValue(value);
            }

        }

        [DataSourceProperty]
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (_isVisible == value) return;
                _isVisible = value;
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Helmet durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string HelmetDurability
        {
            get => _helmetDurability;
            set
            {
                if (_helmetDurability == value) return;
                _helmetDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Shoulders / cloak durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string ShouldersDurability
        {
            get => _shouldersDurability;
            set
            {
                if (_shouldersDurability == value) return;
                _shouldersDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Torso / body armor durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string TorsoDurability
        {
            get => _torsoDurability;
            set
            {
                if (_torsoDurability == value) return;
                _torsoDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Arms / glove durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string ArmsDurability
        {
            get => _armsDurability;
            set
            {
                if (_armsDurability == value) return;
                _armsDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Legs / boot durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string LegsDurability
        {
            get => _legsDurability;
            set
            {
                if (_legsDurability == value) return;
                _legsDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Weapon durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string WeaponDurability
        {
            get => _weaponDurability;
            set
            {
                if (_weaponDurability == value) return;
                _weaponDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Shield durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string ShieldDurability
        {
            get => _shieldDurability;
            set
            {
                if (_shieldDurability == value) return;
                _shieldDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>True if the currently wielded weapon is melee; false if ranged (bow, crossbow, throwing, etc.).</summary>
        [DataSourceProperty]
        public bool IsWeaponMelee
        {
            get => _isWeaponMelee;
            set
            {
                if (_isWeaponMelee == value) return;
                _isWeaponMelee = value;
                OnPropertyChangedWithValue(value);
            }
        }

        /// <summary>Mount armor / harness durability (e.g. "100%").</summary>
        [DataSourceProperty]
        public string MountArmorDurability
        {
            get => _mountArmorDurability;
            set
            {
                if (_mountArmorDurability == value) return;
                _mountArmorDurability = value ?? "";
                OnPropertyChangedWithValue(value);
            }
        }

        public override void RefreshValues() { }
    }
}
