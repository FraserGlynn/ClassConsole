using ClassConsole.Commands;
using System;
using System.Windows.Input;

namespace ClassConsole.ViewModels
{
    /// <summary>
    /// One choice in the rows per page menu.
    /// </summary>
    public class PageSizeOptionViewModel : BaseViewModel
    {
        public int Size { get; }
        public bool IsSelected { get; }
        public ICommand PickCommand { get; }

        public PageSizeOptionViewModel(int size, bool isSelected, Action<int> pick)
        {
            Size = size;
            IsSelected = isSelected;
            PickCommand = new RelayCommand(() => pick(size));
        }
    }
}
