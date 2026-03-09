using TaleWorlds.Library;

namespace DurabilityOverhaul.Missions
{
    /// <summary>ViewModel for in-mission durability HUD. Updated by MissionDurabilityHUDLogic.</summary>
    public class MissionDurabilityHUDVM : ViewModel
    {
        private string _durabilityText = "";
        private bool _isVisible;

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

        public override void RefreshValues() { }
    }
}
