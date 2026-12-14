mod common;
use common::fake_rhino;
use rhino_claude_mcp::bridge::{Bridge, BridgeConfig, BridgeError};
use serde_json::json;
use std::time::Duration;

fn config(port: u16, token_file: std::path::PathBuf) -> BridgeConfig {
    BridgeConfig { port, token_file, timeout: Duration::from_secs(5) }
}

#[test]
fn call_sends_method_params_and_token_and_returns_the_result() {
    let fake = fake_rhino("secreto", false, |req| {
        Some(json!({"id": req["id"], "result": {"echo": req["params"]["x"]}}))
    });
    let mut bridge = Bridge::new(config(fake.port, fake.token_file.clone()));
    let result = bridge.call("ping", json!({"x": 3})).unwrap();
    assert_eq!(result, json!({"echo": 3}));
    let req = fake.requests.recv().unwrap();
    assert_eq!(req["method"], "ping");
    assert_eq!(req["token"], "secreto");
}

#[test]
fn plugin_errors_come_back_as_remote_errors() {
    let fake = fake_rhino("t", false, |req| {
        Some(json!({"id": req["id"], "error": {"code": "script_error", "message": "boom"}}))
    });
    let mut bridge = Bridge::new(config(fake.port, fake.token_file.clone()));
    match bridge.call("run_script", json!({})) {
        Err(BridgeError::Remote { code, .. }) => assert_eq!(code, "script_error"),
        other => panic!("esperaba Remote, llegó {other:?}"),
    }
}

#[test]
fn nothing_listening_means_rhino_is_not_running() {
    let fake = fake_rhino("t", false, |_| None);
    let token_file = fake.token_file.clone();
    let free_port = std::net::TcpListener::bind("127.0.0.1:0").unwrap().local_addr().unwrap().port();
    let mut bridge = Bridge::new(config(free_port, token_file));
    assert!(matches!(bridge.call("ping", json!({})), Err(BridgeError::NotRunning(_))));
}

#[test]
fn missing_token_file_means_the_plugin_is_not_loaded() {
    let fake = fake_rhino("t", false, |req| Some(json!({"id": req["id"], "result": {}})));
    let mut bridge = Bridge::new(config(fake.port, fake.token_file.with_file_name("nope.txt")));
    assert!(matches!(bridge.call("ping", json!({})), Err(BridgeError::NotRunning(_))));
}

#[test]
fn reuses_the_connection_and_reconnects_when_it_drops() {
    let fake = fake_rhino("t", true, |req| Some(json!({"id": req["id"], "result": req["id"]})));
    let mut bridge = Bridge::new(config(fake.port, fake.token_file.clone()));
    assert_eq!(bridge.call("ping", json!({})).unwrap(), json!(1));
    assert_eq!(bridge.call("ping", json!({})).unwrap(), json!(2));
}

#[test]
fn a_plugin_that_never_answers_times_out() {
    let fake = fake_rhino("t", false, |_| None);
    let mut cfg = config(fake.port, fake.token_file.clone());
    cfg.timeout = Duration::from_millis(300);
    let mut bridge = Bridge::new(cfg);
    assert!(matches!(bridge.call("ping", json!({})), Err(BridgeError::Timeout)));
}

#[test]
fn from_env_reads_port_and_token_location() {
    let cfg = BridgeConfig::from_vars(|k| match k {
        "RHINO_CLAUDE_PORT" => Some("9000".into()),
        "APPDATA" => Some("/x/AppData/Roaming".into()),
        _ => None,
    });
    assert_eq!(cfg.port, 9000);
    assert!(cfg.token_file.ends_with("RhinoClaude/token.txt"));
    let default = BridgeConfig::from_vars(|_| None);
    assert_eq!(default.port, 8765);
}
