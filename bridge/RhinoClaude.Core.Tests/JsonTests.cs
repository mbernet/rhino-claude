using System.Collections.Generic;
using RhinoClaude.Core;

public class JsonTests
{
    [Fact]
    public void Round_trips_nested_values_with_escapes_and_unicode()
    {
        var text = "{\"a\":[1,2.5,-3e2,true,false,null],\"s\":\"línea\\n\\\"cita\\\" \\u00e9 \\\\\",\"o\":{}}";
        var parsed = (Dictionary<string, object>)Json.Parse(text);
        var list = (List<object>)parsed["a"];
        Assert.Equal(1L, list[0]);
        Assert.Equal(2.5, list[1]);
        Assert.Equal(-300.0, list[2]);
        Assert.Null(list[5]);
        Assert.Equal("línea\n\"cita\" é \\", parsed["s"]);
        var again = (Dictionary<string, object>)Json.Parse(Json.Serialize(parsed));
        Assert.Equal(parsed["s"], again["s"]);
        Assert.Equal(6, ((List<object>)again["a"]).Count);
    }

    [Fact]
    public void Numbers_are_written_with_a_dot_whatever_the_culture()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("es-ES");
        try { Assert.Equal("[1.5,10]", Json.Serialize(new object[] { 1.5, 10 })); }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void Non_finite_doubles_become_null()
    {
        Assert.Equal("[null]", Json.Serialize(new object[] { double.NaN }));
    }

    [Fact]
    public void Trailing_garbage_is_rejected()
    {
        Assert.Throws<System.FormatException>(() => Json.Parse("{} x"));
    }
}
