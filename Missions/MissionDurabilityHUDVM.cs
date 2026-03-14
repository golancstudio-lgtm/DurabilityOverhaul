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
        private string _weaponSprite = "";
        private string _shieldSprite = "";
        private string _helmetSprite = "";
        private string _shouldersSprite = "";
        private string _torsoSprite = "";
        private string _armsSprite = "";
        private string _legsSprite = "";
        private string _mountArmorSprite = "";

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

        /// <summary>Sprite path for weapon (melee or ranged, set by logic).</summary>
        [DataSourceProperty]
        public string WeaponSprite
        {
            get => _weaponSprite;
            set
            {
                if (_weaponSprite == value) return;
                _weaponSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(WeaponIconHeight));
            }
        }

        /// <summary>Suggested height/width for weapon icon (0 when no sprite, 48 otherwise).</summary>
        [DataSourceProperty]
        public int WeaponIconHeight => string.IsNullOrEmpty(_weaponSprite) ? 0 : 48;

        /// <summary>Sprite path for shield slot.</summary>
        [DataSourceProperty]
        public string ShieldSprite
        {
            get => _shieldSprite;
            set
            {
                if (_shieldSprite == value) return;
                _shieldSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(ShieldIconHeight));
            }
        }

        [DataSourceProperty]
        public int ShieldIconHeight => string.IsNullOrEmpty(_shieldSprite) ? 0 : 48;

        /// <summary>Sprite path for helmet slot.</summary>
        [DataSourceProperty]
        public string HelmetSprite
        {
            get => _helmetSprite;
            set
            {
                if (_helmetSprite == value) return;
                _helmetSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(HelmetIconHeight));
            }
        }

        [DataSourceProperty]
        public int HelmetIconHeight => string.IsNullOrEmpty(_helmetSprite) ? 0 : 48;

        /// <summary>Sprite path for shoulders / cloak slot.</summary>
        [DataSourceProperty]
        public string ShouldersSprite
        {
            get => _shouldersSprite;
            set
            {
                if (_shouldersSprite == value) return;
                _shouldersSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(ShouldersIconHeight));
            }
        }

        [DataSourceProperty]
        public int ShouldersIconHeight => string.IsNullOrEmpty(_shouldersSprite) ? 0 : 48;

        /// <summary>Sprite path for torso / body armor slot.</summary>
        [DataSourceProperty]
        public string TorsoSprite
        {
            get => _torsoSprite;
            set
            {
                if (_torsoSprite == value) return;
                _torsoSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(TorsoIconHeight));
            }
        }

        [DataSourceProperty]
        public int TorsoIconHeight => string.IsNullOrEmpty(_torsoSprite) ? 0 : 48;

        /// <summary>Sprite path for arms / gloves slot.</summary>
        [DataSourceProperty]
        public string ArmsSprite
        {
            get => _armsSprite;
            set
            {
                if (_armsSprite == value) return;
                _armsSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(ArmsIconHeight));
            }
        }

        [DataSourceProperty]
        public int ArmsIconHeight => string.IsNullOrEmpty(_armsSprite) ? 0 : 48;

        /// <summary>Sprite path for legs / boots slot.</summary>
        [DataSourceProperty]
        public string LegsSprite
        {
            get => _legsSprite;
            set
            {
                if (_legsSprite == value) return;
                _legsSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(LegsIconHeight));
            }
        }

        [DataSourceProperty]
        public int LegsIconHeight => string.IsNullOrEmpty(_legsSprite) ? 0 : 48;

        /// <summary>Sprite path for mount armor / harness slot.</summary>
        [DataSourceProperty]
        public string MountArmorSprite
        {
            get => _mountArmorSprite;
            set
            {
                if (_mountArmorSprite == value) return;
                _mountArmorSprite = value ?? "";
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(MountArmorIconHeight));
            }
        }

        [DataSourceProperty]
        public int MountArmorIconHeight => string.IsNullOrEmpty(_mountArmorSprite) ? 0 : 48;

        public override void RefreshValues() { }
    }
}
