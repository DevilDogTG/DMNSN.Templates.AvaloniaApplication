using System;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using DMNSN.Templates.AvaloniaApplication.ViewModels;

namespace DMNSN.Templates.AvaloniaApplication;

/// <summary>
/// Maps a view-model instance to its view by naming convention: <c>FooViewModel</c> in
/// <c>...ViewModels</c> resolves to <c>FooView</c> in <c>...Views</c>. Wired up in App.axaml as an
/// <see cref="Avalonia.Controls.Templates.IDataTemplate"/>.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
    /// <inheritdoc />
    public Control? Build(object? data)
    {
        if (data is null)
            return null;

        var name = data.GetType().FullName!
            .Replace("ViewModel", "View", StringComparison.Ordinal)
            .Replace(".ViewModels.", ".Views.", StringComparison.Ordinal);
        var type = Type.GetType(name);

        return type is not null
            ? (Control)Activator.CreateInstance(type)!
            : new TextBlock { Text = $"View not found: {name}" };
    }

    /// <inheritdoc />
    public bool Match(object? data) => data is ViewModelBase;
}
