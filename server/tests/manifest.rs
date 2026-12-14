//! El manifiesto de la extensión de Claude Desktop debe coincidir con el servidor.
use serde_json::Value;

fn manifest() -> Value {
    let text = std::fs::read_to_string(concat!(env!("CARGO_MANIFEST_DIR"), "/../packaging/manifest.json"))
        .expect("packaging/manifest.json");
    serde_json::from_str(&text).unwrap()
}

#[test]
fn manifest_version_matches_the_server() {
    assert_eq!(manifest()["version"], env!("CARGO_PKG_VERSION"));
}

#[test]
fn manifest_lists_exactly_the_tools_the_server_offers() {
    let mut listed: Vec<String> = manifest()["tools"].as_array().unwrap().iter()
        .map(|t| t["name"].as_str().unwrap().to_string()).collect();
    let mut offered: Vec<String> = rhino_claude_mcp::tools::definitions().as_array().unwrap().iter()
        .map(|t| t["name"].as_str().unwrap().to_string()).collect();
    listed.sort();
    offered.sort();
    assert_eq!(listed, offered);
}

#[test]
fn manifest_runs_the_windows_binary() {
    let m = manifest();
    assert_eq!(m["server"]["type"], "binary");
    assert_eq!(m["compatibility"]["platforms"], serde_json::json!(["win32"]));
}
