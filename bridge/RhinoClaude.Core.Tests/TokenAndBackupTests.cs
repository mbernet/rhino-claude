using System;
using System.IO;
using System.Linq;
using RhinoClaude.Core;

public class TokenFileTests
{
    [Fact]
    public void Creates_a_fresh_random_token_file_with_its_folder()
    {
        var path = Path.Combine(Path.GetTempPath(), "rc-" + Guid.NewGuid(), "sub", "token.txt");
        var t1 = TokenFile.Create(path);
        Assert.Equal(t1, File.ReadAllText(path));
        Assert.Equal(64, t1.Length);
        Assert.True(t1.All(Uri.IsHexDigit));
        Assert.NotEqual(t1, TokenFile.Create(path));
    }
}

public class TokenFileOrderTests
{
    [Fact]
    public void A_new_token_is_only_written_when_asked()
    {
        var path = Path.Combine(Path.GetTempPath(), "rc-" + Guid.NewGuid(), "token.txt");
        var token = TokenFile.NewToken();
        Assert.Equal(64, token.Length);
        Assert.NotEqual(token, TokenFile.NewToken());
        Assert.False(File.Exists(path));
        TokenFile.Write(path, token);
        Assert.Equal(token, File.ReadAllText(path));
    }
}

public class BackupsTests
{
    static string NewDir() => Path.Combine(Path.GetTempPath(), "rc-bk-" + Guid.NewGuid());

    static string Save(string dir, string doc, DateTime when) =>
        Backups.Save(dir, doc, when, path => File.WriteAllText(path, "3dm"));

    [Fact]
    public void Writes_a_timestamped_copy_named_after_the_document()
    {
        var dir = NewDir();
        var path = Save(dir, "Mueble 02 Oct -2025.3dm", new DateTime(2026, 12, 14, 16, 5, 9));
        Assert.Equal(Path.Combine(dir, "Mueble 02 Oct -2025-20261214-160509.3dm"), path);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Keeps_only_the_newest_ten_of_each_document()
    {
        var dir = NewDir();
        var start = new DateTime(2026, 1, 1);
        for (var i = 0; i < 12; i++) Save(dir, "modelo.3dm", start.AddMinutes(i));
        Save(dir, "otra.3dm", start);
        var modelo = Directory.GetFiles(dir, "modelo-*.3dm").Select(Path.GetFileName).OrderBy(n => n).ToList();
        Assert.Equal(10, modelo.Count);
        Assert.Equal("modelo-20260101-000200.3dm", modelo.First());
        Assert.Single(Directory.GetFiles(dir, "otra-*.3dm"));
    }

    [Fact]
    public void Unsaved_documents_and_odd_characters_get_a_safe_name()
    {
        var dir = NewDir();
        var when = new DateTime(2026, 1, 1);
        Assert.Equal("sin-titulo-20260101-000000.3dm", Path.GetFileName(Save(dir, null!, when)));
        Assert.Equal("a_b-20260101-000000.3dm", Path.GetFileName(Save(dir, "a:b.3dm", when)));
    }
}
