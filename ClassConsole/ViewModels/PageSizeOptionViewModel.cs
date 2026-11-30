using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;

namespace ClassConsole.ViewModels
{
    /// <summary>
    /// One choice in the rows per page menu.
    /// </summary>
    public partial class PageSizeOptionViewModel : ObservableObject
    {
        public int Size { get; }
        public bool IsSelected { get; }

        private readonly Action<int> _pick;

        public PageSizeOptionViewModel(int size, bool isSelected, Action<int> pick)
        {
            Size = size;
            IsSelected = isSelected;
            _pick = pick;
        }

        [RelayCommand]
        private void Pick() => _pick(Size);
    }
}
