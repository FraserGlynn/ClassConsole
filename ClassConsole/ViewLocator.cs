using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ClassConsole.ViewModels;
using System;
using System.Diagnostics.CodeAnalysis;

namespace ClassConsole
{
    /// <summary>
    /// Finds the view for a view model by name: ClassConsole.ViewModels.XViewModel shows ClassConsole.Views.XView.
    /// </summary>
    [RequiresUnreferencedCode(
        "Finding views by name uses reflection, which trimming could remove.",
        Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
    public class ViewLocator : IDataTemplate
    {
        public Control? Build(object? param)
        {
            if (param == null)
            {
                return null;
            }

            string viewName = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
            Type? viewType = Type.GetType(viewName);

            if (viewType != null)
            {
                return (Control)Activator.CreateInstance(viewType)!;
            }

            return new TextBlock { Text = "View not found: " + viewName };
        }

        public bool Match(object? data)
        {
            return data is ViewModel;
        }
    }
}
