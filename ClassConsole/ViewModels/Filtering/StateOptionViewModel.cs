using ClassConsole.Models;

namespace ClassConsole.ViewModels.Filtering
{
    public class StateOptionViewModel : BaseViewModel
    {
        public ClassroomState State { get; }
        public string Name => ClassroomStateNames.GetName(State);

        public bool IsSelected
        {
            get => Get<bool>();
            set => Set(value);
        }

        public StateOptionViewModel(ClassroomState state, bool isSelected)
        {
            State = state;
            IsSelected = isSelected;
        }
    }
}
