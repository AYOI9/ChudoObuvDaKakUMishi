using System.Windows.Input;

namespace ChudoObuvStore.Infrastructure
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> executeAction;
        private readonly Predicate<object?>? canExecutePredicate;

        public RelayCommand(Action executeAction)
        {
            this.executeAction = _ => executeAction();
            canExecutePredicate = null;
        }

        public RelayCommand(Action executeAction, Func<bool> canExecuteFunction)
        {
            this.executeAction = _ => executeAction();
            canExecutePredicate = _ => canExecuteFunction();
        }

        public RelayCommand(Action<object?> executeAction, Predicate<object?>? canExecutePredicate = null)
        {
            this.executeAction = executeAction;
            this.canExecutePredicate = canExecutePredicate;
        }

        public event EventHandler? CanExecuteChanged
        {
            add
            {
                CommandManager.RequerySuggested += value;
            }
            remove
            {
                CommandManager.RequerySuggested -= value;
            }
        }

        public bool CanExecute(object? parameter)
        {
            if (canExecutePredicate == null)
            {
                return true;
            }

            return canExecutePredicate(parameter);
        }

        public void Execute(object? parameter)
        {
            executeAction(parameter);
        }
    }
}
