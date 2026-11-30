using ClassConsole.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassConsole.ViewModels.Filtering
{
    public partial class StateOptionViewModel : ObservableObject
    {
        public ClassroomState State { get; }
        public string Name => ClassroomStateNames.GetName(State);

        [ObservableProperty]
        public partial bool IsSelected { get; set; }

        public StateOptionViewModel(ClassroomState state, bool isSelected)
        {
            State = state;
            IsSelected = isSelected;
        }
    }
}
