using System.Collections.Generic;
using RhinoClaude.Core;

public class DispatcherTests
{
    static Dictionary<string, object> Reply(Dispatcher d, string line) =>
        (Dictionary<string, object>)Json.Parse(d.Handle(line));

    static string ErrorCode(Dictionary<string, object> reply) =>
        (string)((Dictionary<string, object>)reply["error"])["code"];

    [Fact]
    public void Calls_the_registered_handler_and_returns_its_result_with_the_same_id()
    {
        var d = new Dispatcher("tok");
        d.Register("ping", p => new Dictionary<string, object> { ["x"] = p["x"] });
        var r = Reply(d, "{\"id\":4,\"token\":\"tok\",\"method\":\"ping\",\"params\":{\"x\":\"hola\"}}");
        Assert.Equal(4L, r["id"]);
        Assert.Equal("hola", ((Dictionary<string, object>)r["result"])["x"]);
    }
}

public class DispatcherErrorTests
{
    static Dictionary<string, object> Reply(Dispatcher d, string line) =>
        (Dictionary<string, object>)Json.Parse(d.Handle(line));

    static string Code(Dictionary<string, object> r) =>
        (string)((Dictionary<string, object>)r["error"])["code"];

    static Dispatcher WithPing()
    {
        var d = new Dispatcher("tok");
        d.Register("ping", p => "pong");
        d.Register("boom", p => throw new BridgeException("script_error", "NameError"));
        d.Register("crash", p => throw new System.InvalidOperationException("x"));
        return d;
    }

    [Fact]
    public void Wrong_or_missing_token_is_unauthorized_and_handler_does_not_run()
    {
        var ran = false;
        var d = new Dispatcher("tok");
        d.Register("ping", p => { ran = true; return null; });
        Assert.Equal("unauthorized", Code(Reply(d, "{\"id\":1,\"token\":\"bad\",\"method\":\"ping\"}")));
        Assert.Equal("unauthorized", Code(Reply(d, "{\"id\":1,\"method\":\"ping\"}")));
        Assert.False(ran);
    }

    [Fact]
    public void Malformed_json_is_bad_request()
    {
        Assert.Equal("bad_request", Code(Reply(WithPing(), "{nope")));
    }

    [Fact]
    public void Unknown_method_is_reported()
    {
        Assert.Equal("unknown_method", Code(Reply(WithPing(), "{\"id\":1,\"token\":\"tok\",\"method\":\"x\"}")));
    }

    [Fact]
    public void Handler_errors_keep_their_code_and_unexpected_ones_are_internal()
    {
        var d = WithPing();
        Assert.Equal("script_error", Code(Reply(d, "{\"id\":1,\"token\":\"tok\",\"method\":\"boom\"}")));
        var r = Reply(d, "{\"id\":2,\"token\":\"tok\",\"method\":\"crash\"}");
        Assert.Equal("internal", Code(r));
        Assert.Equal(2L, r["id"]);
    }

    [Fact]
    public void Missing_params_reach_the_handler_as_empty()
    {
        var d = new Dispatcher("tok");
        d.Register("count", p => p.Count);
        var r = Reply(d, "{\"id\":1,\"token\":\"tok\",\"method\":\"count\"}");
        Assert.Equal(0L, r["result"]);
    }
}
