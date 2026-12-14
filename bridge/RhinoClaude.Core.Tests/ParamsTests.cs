using System.Collections.Generic;
using RhinoClaude.Core;

public class ParamsTests
{
    static Dictionary<string, object> P(string json) => (Dictionary<string, object>)Json.Parse(json);

    [Fact]
    public void Reads_values_or_falls_back_to_defaults()
    {
        var p = P("{\"view\":\"Top\",\"width\":800,\"scale\":1.5,\"all\":true}");
        Assert.Equal("Top", Params.String(p, "view", "Perspective"));
        Assert.Equal("Perspective", Params.String(p, "missing", "Perspective"));
        Assert.Equal(800, Params.Int(p, "width", 1200));
        Assert.Equal(1200, Params.Int(p, "height", 1200));
        Assert.Equal(1.5, Params.Double(p, "scale", 1));
        Assert.Equal(800.0, Params.Double(p, "width", 1));
        Assert.True(Params.Bool(p, "all", false));
        Assert.Null(Params.String(p, "missing", null));
    }

    [Fact]
    public void Wrong_types_and_missing_required_values_are_bad_requests()
    {
        var p = P("{\"width\":\"ancho\"}");
        var e = Assert.Throws<BridgeException>(() => Params.Int(p, "width", 1));
        Assert.Equal("bad_request", e.Code);
        Assert.Equal("bad_request", Assert.Throws<BridgeException>(() => Params.RequiredString(p, "code")).Code);
    }
}
