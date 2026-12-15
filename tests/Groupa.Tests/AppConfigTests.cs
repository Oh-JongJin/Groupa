using System.Text.Encodings.Web;
using System.Text.Json;
using JumpListLauncher.Models;

namespace Groupa.Tests;

public class AppConfigTests
{
    // What the popup and the group settings window write config.json with
    private static readonly JsonSerializerOptions SaveOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static AppConfig Load(string json)
    {
        var config = JsonSerializer.Deserialize<AppConfig>(json);
        Assert.NotNull(config);
        config.MigrateIfNeeded();
        return config;
    }

    [Fact]
    public void ReadsGroups()
    {
        var config = Load("""
            {
              "groups": [
                { "group_name": "업무", "apps": [
                    { "name": "메모장", "path": "C:\\Windows\\System32\\notepad.exe" },
                    { "name": "", "path": "calc.exe" } ] },
                { "group_name": "Web", "apps": [ { "name": "GitHub", "path": "https://github.com" } ] }
              ]
            }
            """);

        Assert.Equal(new[] { "업무", "Web" }, config.Groups.Select(g => g.GroupName));
        Assert.Equal(2, config.Groups[0].Apps.Count);
        Assert.Equal("메모장", config.Groups[0].Apps[0].Name);
        Assert.Equal(@"C:\Windows\System32\notepad.exe", config.Groups[0].Apps[0].Path);
        Assert.Equal("", config.Groups[0].Apps[1].Name);
        Assert.Equal("https://github.com", config.Groups[1].Apps[0].Path);
    }

    [Fact]
    public void MovesTheOldSingleGroupIntoAGroup()
    {
        var config = Load("""
            { "group_name": "내 앱", "apps": [ { "name": "메모장", "path": "notepad.exe" }, { "path": "calc.exe" } ] }
            """);

        var group = Assert.Single(config.Groups);
        Assert.Equal("내 앱", group.GroupName);
        Assert.Equal(new[] { "notepad.exe", "calc.exe" }, group.Apps.Select(a => a.Path));
        Assert.Null(config.GroupName);
        Assert.Null(config.Apps);
    }

    [Fact]
    public void AnOldSingleGroupWithoutANameIsCalledGroupa()
    {
        var config = Load("""{ "apps": [ { "name": "", "path": "notepad.exe" } ] }""");

        var group = Assert.Single(config.Groups);
        Assert.Equal("Groupa", group.GroupName);
        Assert.Single(group.Apps);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "groups": [] }""")]
    [InlineData("""{ "group_name": "이름만", "apps": [] }""")] // an old file without apps has nothing to move
    public void AnEmptyConfigGetsOneEmptyGroup(string json)
    {
        var config = Load(json);

        var group = Assert.Single(config.Groups);
        Assert.Equal("Groupa", group.GroupName);
        Assert.Empty(group.Apps);
    }

    [Fact]
    public void GroupsWinOverOldFieldsLeftInTheFile()
    {
        var config = Load("""
            {
              "groups": [ { "group_name": "A", "apps": [ { "name": "", "path": "a.exe" } ] } ],
              "group_name": "old", "apps": [ { "name": "", "path": "old.exe" } ]
            }
            """);

        var group = Assert.Single(config.Groups);
        Assert.Equal("A", group.GroupName);
        Assert.Equal("a.exe", Assert.Single(group.Apps).Path);
    }

    [Fact]
    public void MissingValuesGetDefaults()
    {
        var config = Load("""{ "groups": [ {}, { "apps": [ {} ] } ] }""");

        Assert.Equal(2, config.Groups.Count);
        Assert.Equal("Groupa", config.Groups[0].GroupName);
        Assert.Empty(config.Groups[0].Apps);
        var app = Assert.Single(config.Groups[1].Apps);
        Assert.Equal("", app.Name);
        Assert.Equal("", app.Path);
    }

    [Fact]
    public void UnknownFieldsAreIgnored()
    {
        var config = Load("""
            { "version": 3, "groups": [ { "group_name": "A", "color": "red", "apps": [ { "path": "a.exe", "args": "-x" } ] } ] }
            """);

        Assert.Equal("a.exe", Assert.Single(Assert.Single(config.Groups).Apps).Path);
    }

    [Fact]
    public void MigratingTwiceChangesNothing()
    {
        var config = Load("""{ "group_name": "내 앱", "apps": [ { "name": "", "path": "notepad.exe" } ] }""");
        config.MigrateIfNeeded();

        Assert.Equal("내 앱", Assert.Single(config.Groups).GroupName);
        Assert.Single(config.Groups[0].Apps);
    }

    [Fact]
    public void SavedConfigReadsBackTheSame()
    {
        var config = new AppConfig();
        config.Groups.Add(new AppGroup
        {
            GroupName = "업무 & 도구",
            Apps = { new AppEntry { Name = "메모장", Path = @"C:\Program Files\앱\app.exe" }, new AppEntry { Path = "https://example.com/?a=1&b=2" } },
        });
        config.Groups.Add(new AppGroup { GroupName = "빈 그룹" });

        var json = JsonSerializer.Serialize(config, SaveOptions);
        var back = Load(json);

        Assert.Contains("업무 & 도구", json); // Korean and '&' stay readable in the file
        Assert.Equal(new[] { "업무 & 도구", "빈 그룹" }, back.Groups.Select(g => g.GroupName));
        Assert.Equal("메모장", back.Groups[0].Apps[0].Name);
        Assert.Equal(@"C:\Program Files\앱\app.exe", back.Groups[0].Apps[0].Path);
        Assert.Equal("https://example.com/?a=1&b=2", back.Groups[0].Apps[1].Path);
        Assert.Empty(back.Groups[1].Apps);
    }

    [Fact]
    public void AFileThatIsNotAConfigObjectIsAnError()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<AppConfig>("not json"));
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<AppConfig>("[]"));
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<AppConfig>("""{ "groups": "none" }"""));
    }
}
