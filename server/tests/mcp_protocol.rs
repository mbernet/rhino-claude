use rhino_claude_mcp::mcp::Server;
use serde_json::{json, Value};

fn call(server: &mut Server, msg: Value) -> Option<Value> {
    server
        .handle_line(&msg.to_string())
        .map(|s| serde_json::from_str(&s).expect("response is JSON"))
}

#[test]
fn initialize_answers_with_capabilities_and_instructions() {
    let mut s = Server::default();
    let r = call(&mut s, json!({"jsonrpc":"2.0","id":1,"method":"initialize",
        "params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"t","version":"0"}}}))
        .unwrap();
    assert_eq!(r["id"], 1);
    assert_eq!(r["result"]["protocolVersion"], "2025-06-18");
    assert!(r["result"]["capabilities"]["tools"].is_object());
    assert_eq!(r["result"]["serverInfo"]["name"], "rhino-claude");
    assert!(!r["result"]["instructions"].as_str().unwrap().is_empty());
}

#[test]
fn notifications_get_no_reply() {
    let mut s = Server::default();
    assert!(call(&mut s, json!({"jsonrpc":"2.0","method":"notifications/initialized"})).is_none());
}

#[test]
fn ping_answers_empty_result() {
    let mut s = Server::default();
    let r = call(&mut s, json!({"jsonrpc":"2.0","id":"a","method":"ping"})).unwrap();
    assert_eq!(r["id"], "a");
    assert_eq!(r["result"], json!({}));
}

#[test]
fn unknown_method_is_a_method_not_found_error() {
    let mut s = Server::default();
    let r = call(&mut s, json!({"jsonrpc":"2.0","id":7,"method":"resources/list"})).unwrap();
    assert_eq!(r["error"]["code"], -32601);
    assert!(r.get("result").is_none());
}

#[test]
fn malformed_json_is_a_parse_error() {
    let mut s = Server::default();
    let r: Value = serde_json::from_str(&s.handle_line("{not json").unwrap()).unwrap();
    assert_eq!(r["error"]["code"], -32700);
    assert_eq!(r["id"], Value::Null);
}

#[test]
fn tools_list_offers_every_rhino_tool_with_a_schema() {
    let mut s = Server::default();
    let r = call(&mut s, json!({"jsonrpc":"2.0","id":2,"method":"tools/list"})).unwrap();
    let tools = r["result"]["tools"].as_array().unwrap();
    let names: Vec<&str> = tools.iter().map(|t| t["name"].as_str().unwrap()).collect();
    for n in ["rhino_status","rhino_document","rhino_list_objects","rhino_selection",
              "rhino_capture","rhino_run_script","rhino_undo"] {
        assert!(names.contains(&n), "falta {n}");
    }
    for t in tools {
        assert_eq!(t["inputSchema"]["type"], "object");
        assert!(!t["description"].as_str().unwrap().is_empty());
    }
    let run = tools.iter().find(|t| t["name"] == "rhino_run_script").unwrap();
    assert_eq!(run["inputSchema"]["required"], json!(["code", "description"]));
}
