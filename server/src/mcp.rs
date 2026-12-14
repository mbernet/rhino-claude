//! Servidor MCP por stdio: una petición JSON-RPC por línea.
use crate::bridge::{Bridge, BridgeConfig};
use crate::{guard, tools};
use serde_json::{json, Value};

const SUPPORTED_VERSIONS: &[&str] = &["2025-06-18", "2025-03-26", "2024-11-05"];

pub const INSTRUCTIONS: &str = include_str!("instructions.md");

pub struct Server {
    bridge: Bridge,
}

impl Default for Server {
    fn default() -> Self {
        Server::new(BridgeConfig::from_env())
    }
}

impl Server {
    pub fn new(config: BridgeConfig) -> Self {
        Server { bridge: Bridge::new(config) }
    }

    /// Procesa una línea recibida. Devuelve la línea de respuesta, o `None` si el
    /// mensaje no la necesita (notificaciones).
    pub fn handle_line(&mut self, line: &str) -> Option<String> {
        let msg: Value = match serde_json::from_str(line) {
            Ok(v) => v,
            Err(_) => return Some(error(Value::Null, -32700, "Parse error")),
        };
        let id = msg.get("id").cloned()?;
        let method = msg["method"].as_str().unwrap_or_default();
        let result = match method {
            "initialize" => self.initialize(&msg["params"]),
            "ping" => json!({}),
            "tools/list" => json!({"tools": tools::definitions()}),
            "tools/call" => match self.call_tool(&msg["params"]) {
                Some(result) => result,
                None => {
                    let name = msg["params"]["name"].as_str().unwrap_or_default();
                    return Some(error(id, -32602, &format!("Unknown tool: {name}")));
                }
            },
            _ => return Some(error(id, -32601, &format!("Method not found: {method}"))),
        };
        Some(json!({"jsonrpc": "2.0", "id": id, "result": result}).to_string())
    }

    fn initialize(&self, params: &Value) -> Value {
        let asked = params["protocolVersion"].as_str().unwrap_or_default();
        let version = SUPPORTED_VERSIONS
            .iter()
            .find(|v| **v == asked)
            .unwrap_or(&SUPPORTED_VERSIONS[0]);
        json!({
            "protocolVersion": version,
            "capabilities": {"tools": {}},
            "serverInfo": {"name": "rhino-claude", "version": env!("CARGO_PKG_VERSION")},
            "instructions": INSTRUCTIONS,
        })
    }
}

impl Server {
    /// Ejecuta una herramienta. `None` si la herramienta no existe.
    fn call_tool(&mut self, params: &Value) -> Option<Value> {
        let name = params["name"].as_str().unwrap_or_default();
        let args = match &params["arguments"] {
            Value::Null => json!({}),
            a => a.clone(),
        };
        let method = match name {
            "rhino_status" => "ping",
            "rhino_document" => "document_info",
            "rhino_list_objects" => "list_objects",
            "rhino_selection" => "get_selection",
            "rhino_capture" => "capture_view",
            "rhino_run_script" => "run_script",
            "rhino_undo" => "undo",
            _ => return None,
        };
        if method == "run_script"
            && let Err(why) = check_run_script(&args)
        {
            return Some(tool_error(&why));
        }
        Some(match self.bridge.call(method, args) {
            Ok(result) if method == "capture_view" => capture_content(&result),
            Ok(result) => tool_text(&serde_json::to_string_pretty(&result).unwrap_or_default()),
            Err(e) => tool_error(&e.to_string()),
        })
    }
}

fn check_run_script(args: &Value) -> Result<(), String> {
    let code = args["code"].as_str().filter(|c| !c.trim().is_empty());
    let description = args["description"].as_str().filter(|d| !d.trim().is_empty());
    match (code, description) {
        (Some(code), Some(_)) => guard::check_script(code),
        _ => Err("Faltan `code` y/o `description`.".into()),
    }
}

fn capture_content(result: &Value) -> Value {
    let caption = format!(
        "Vista {} ({}×{})",
        result["view"].as_str().unwrap_or("?"),
        result["width"],
        result["height"]
    );
    json!({"isError": false, "content": [
        {"type": "image", "mimeType": "image/png", "data": result["png_base64"]},
        {"type": "text", "text": caption},
    ]})
}

fn tool_text(text: &str) -> Value {
    json!({"isError": false, "content": [{"type": "text", "text": text}]})
}

fn tool_error(text: &str) -> Value {
    json!({"isError": true, "content": [{"type": "text", "text": text}]})
}

fn error(id: Value, code: i64, message: &str) -> String {
    json!({"jsonrpc": "2.0", "id": id, "error": {"code": code, "message": message}}).to_string()
}
