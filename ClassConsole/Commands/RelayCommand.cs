using System;

namespace ClassConsole.Commands
{
    public class RelayCommand : Command
    {
        private readonly Action<object?> _action;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action action, Func<bool>? canExecute = null)
        {
            _action = parameter => action();
            _canExecute = canExecute;
        }

        public RelayCommand(Action<object?> action, Func<bool>? canExecute = null)
        {
            _action = action;
            _canExecute = canExecute;
        }

        public override bool CanExecute(object? parameter)
        {
            if (_canExecute == null)
            {
                return true;
            }

            return _canExecute();
        }

        public override void Execute(object? parameter) => _action(parameter);
    }
}
