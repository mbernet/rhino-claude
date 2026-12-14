mod common;
use common::fake_rhino;
use rhino_claude_mcp::bridge::BridgeConfig;
use rhino_claude_mcp::mcp::Server;
use serde_json::{json, Value};
use std::time::Duration;

fn server_for(fake: &common::FakeRhino) -> Server {
    Server::new(BridgeConfig {
        port: fake.port,
        token_file: fake.token_file.clone(),
        timeout: Duration::from_secs(5),
    })
}

fn call_tool(s: &mut Server, name: &str, args: Value) -> Value {
    let msg = json!({"jsonrpc":"2.0","id":9,"method":"tools/call","params":{"name":name,"arguments":args}});
    serde_json::from_str(&s.handle_line(&msg.to_string()).unwrap()).unwrap()
}

fn echo_rhino() -> common::FakeRhino {
    fake_rhino("t", false, |req| {
        let result = match req["method"].as_str().unwrap() {
            "capture_view" => json!({"png_base64": "iVBORw0K", "view": "Top", "width": 10, "height": 10}),
            _ => json!({"method": req["method"], "params": req["params"]}),
        };
        Some(json!({"id": req["id"], "result": result}))
    })
}

#[test]
fn each_tool_calls_its_plugin_method_with_the_arguments() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    for (tool, method) in [
        ("rhino_status", "ping"),
        ("rhino_document", "document_info"),
        ("rhino_list_objects", "list_objects"),
        ("rhino_selection", "get_selection"),
        ("rhino_undo", "undo"),
    ] {
        let r = call_tool(&mut s, tool, json!({"layer": "Base"}));
        assert_eq!(r["result"]["isError"], false, "{tool}");
        let req = fake.requests.recv().unwrap();
        assert_eq!(req["method"], method);
        assert_eq!(req["params"]["layer"], "Base");
        let text = r["result"]["content"][0]["text"].as_str().unwrap();
        let data: Value = serde_json::from_str(text).unwrap();
        assert_eq!(data["method"], method);
    }
}

#[test]
fn capture_returns_an_mcp_image() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    let r = call_tool(&mut s, "rhino_capture", json!({"view": "Top"}));
    let image = &r["result"]["content"][0];
    assert_eq!(image["type"], "image");
    assert_eq!(image["mimeType"], "image/png");
    assert_eq!(image["data"], "iVBORw0K");
}

#[test]
fn run_script_is_forwarded_when_safe() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    let r = call_tool(&mut s, "rhino_run_script",
        json!({"code": "import rhinoscriptsyntax as rs\nrs.MoveObject(x, (0,0,10))", "description": "subir"}));
    assert_eq!(r["result"]["isError"], false);
    assert_eq!(fake.requests.recv().unwrap()["method"], "run_script");
}

#[test]
fn dangerous_scripts_are_refused_without_reaching_rhino() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    for code in [
        "import os\nos.remove('C:/x.3dm')",
        "import shutil; shutil.rmtree(p)",
        "rs.Command('_-Save _Enter')",
        "Rhino.RhinoApp.RunScript(\"_Exit\", False)",
        "rs.Command(\"-_Close\")",
        "Rhino.RhinoApp.Exit()",
        "System.IO.File.Delete(path)",
    ] {
        let r = call_tool(&mut s, "rhino_run_script", json!({"code": code, "description": "x"}));
        assert_eq!(r["result"]["isError"], true, "{code}");
    }
    assert!(fake.requests.try_recv().is_err(), "no debe llegar nada a Rhino");
}

#[test]
fn run_script_without_code_is_a_tool_error() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    let r = call_tool(&mut s, "rhino_run_script", json!({"description": "x"}));
    assert_eq!(r["result"]["isError"], true);
}

#[test]
fn rhino_errors_become_tool_errors_not_protocol_errors() {
    let fake = fake_rhino("t", false, |req| {
        Some(json!({"id": req["id"], "error": {"code": "script_error", "message": "NameError"}}))
    });
    let mut s = server_for(&fake);
    let r = call_tool(&mut s, "rhino_run_script", json!({"code": "x", "description": "y"}));
    assert_eq!(r["result"]["isError"], true);
    assert!(r.get("error").is_none());
}

#[test]
fn closed_rhino_is_a_tool_error() {
    let free = std::net::TcpListener::bind("127.0.0.1:0").unwrap().local_addr().unwrap().port();
    let mut s = Server::new(BridgeConfig {
        port: free, token_file: "/nope/token.txt".into(), timeout: Duration::from_secs(1) });
    let r = call_tool(&mut s, "rhino_status", json!({}));
    assert_eq!(r["result"]["isError"], true);
}

#[test]
fn unknown_tool_is_an_invalid_params_error() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    let r = call_tool(&mut s, "rhino_explode", json!({}));
    assert_eq!(r["error"]["code"], -32602);
}

#[test]
fn harmless_code_mentioning_save_words_is_allowed() {
    let fake = echo_rhino();
    let mut s = server_for(&fake);
    let r = call_tool(&mut s, "rhino_run_script",
        json!({"code": "saved = 3\nclose_enough = True\nprint(saved)", "description": "x"}));
    assert_eq!(r["result"]["isError"], false);
}
