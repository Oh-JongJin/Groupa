using JumpListLauncher;

namespace Groupa.Tests;

/// <summary>Renaming an item in place in the group settings list.</summary>
public class AppEditItemRenameTests
{
    private static AppEditItem Item(string name = "", string? autoName = "Tool") =>
        new() { Path = @"D:\Apps\tool-" + Guid.NewGuid().ToString("N") + ".exe", Name = name, AutoName = autoName };

    [Fact]
    public void TheEditStartsWithTheNameOnScreen()
    {
        var item = Item(autoName: "Tool");
        item.BeginRename();

        Assert.True(item.IsRenaming);
        Assert.Equal("Tool", item.RenameText);
    }

    [Fact]
    public void ANewNameIsKept()
    {
        var item = Item();
        item.BeginRename();
        item.RenameText = "  My tool ";
        item.EndRename(keep: true);

        Assert.False(item.IsRenaming);
        Assert.Equal("My tool", item.Name);
        Assert.Equal("My tool", item.DisplayName);
    }

    /// <summary>Otherwise pressing Enter without typing would freeze the automatic name into a custom one.</summary>
    [Fact]
    public void AnUnchangedAutomaticNameStaysAutomatic()
    {
        var item = Item(autoName: "Tool");
        item.BeginRename();
        item.EndRename(keep: true);

        Assert.Equal("", item.Name);
    }

    [Fact]
    public void AnEmptyNameGoesBackToTheAutomaticOne()
    {
        var item = Item(name: "Mine", autoName: "Tool");
        item.BeginRename();
        item.RenameText = "   ";
        item.EndRename(keep: true);

        Assert.Equal("", item.Name);
        Assert.Equal("Tool", item.DisplayName);
    }

    [Fact]
    public void CancellingKeepsTheOldName()
    {
        var item = Item(name: "Mine");
        item.BeginRename();
        item.RenameText = "Other";
        item.EndRename(keep: false);

        Assert.False(item.IsRenaming);
        Assert.Equal("Mine", item.Name);
    }

    /// <summary>The automatic name can arrive from the background while the box is open.</summary>
    [Fact]
    public void ANameThatArrivesMeanwhileDoesNotMakeTheEditCountAsAChange()
    {
        var item = Item(autoName: null);
        item.BeginRename();
        var shown = item.RenameText;
        item.AutoName = "Tool";
        item.EndRename(keep: true);

        Assert.NotEqual("Tool", shown);
        Assert.Equal("", item.Name);
        Assert.Equal("Tool", item.DisplayName);
    }

    [Fact]
    public void EndingTwiceDoesNothingTheSecondTime()
    {
        var item = Item();
        item.BeginRename();
        item.RenameText = "First";
        item.EndRename(keep: true);

        item.RenameText = "Second";
        item.EndRename(keep: true);

        Assert.Equal("First", item.Name);
    }

    [Fact]
    public void TheListIsToldWhenTheEditStartsAndEnds()
    {
        var item = Item();
        var changed = new List<string?>();
        item.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        item.BeginRename();
        Assert.Contains(nameof(AppEditItem.IsRenaming), changed);
        Assert.Contains(nameof(AppEditItem.RenameText), changed);

        changed.Clear();
        item.EndRename(keep: false);
        Assert.Contains(nameof(AppEditItem.IsRenaming), changed);
    }
}
