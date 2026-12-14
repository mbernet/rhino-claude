//! Cliente del plugin RhinoClaude: JSON por líneas sobre TCP en 127.0.0.1.
use serde_json::{json, Value};
use std::io::{self, BufRead, BufReader, Write};
use std::net::{SocketAddr, TcpStream};
use std::path::PathBuf;
use std::time::Duration;

pub const DEFAULT_PORT: u16 = 8765;
const CONNECT_TIMEOUT: Duration = Duration::from_secs(2);

pub struct BridgeConfig {
    pub port: u16,
    pub token_file: PathBuf,
    /// Tiempo máximo de espera de una respuesta (los scripts pueden tardar).
    pub timeout: Duration,
}

impl BridgeConfig {
    pub fn from_env() -> Self {
        Self::from_vars(|k| std::env::var(k).ok())
    }

    /// Igual que `from_env`, pero leyendo las variables con `var` (para tests).
    pub fn from_vars(var: impl Fn(&str) -> Option<String>) -> Self {
        let port = var("RHINO_CLAUDE_PORT")
            .and_then(|p| p.parse().ok())
            .unwrap_or(DEFAULT_PORT);
        let token_file = match var("RHINO_CLAUDE_TOKEN_FILE") {
            Some(p) => PathBuf::from(p),
            None => {
                let base = var("APPDATA")
                    .map(PathBuf::from)
                    .unwrap_or_else(std::env::temp_dir);
                base.join("RhinoClaude").join("token.txt")
            }
        };
        BridgeConfig { port, token_file, timeout: Duration::from_secs(180) }
    }
}

#[derive(Debug)]
pub enum BridgeError {
    /// Rhino no está abierto o el plugin no está cargado.
    NotRunning(String),
    /// El plugin no respondió a tiempo.
    Timeout,
    /// El plugin respondió con un error.
    Remote { code: String, message: String },
    /// Respuesta que no se entiende.
    Protocol(String),
}

impl std::fmt::Display for BridgeError {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match self {
            BridgeError::NotRunning(why) => write!(
                f,
                "Rhino 7 no está abierto o el plugin RhinoClaude no está cargado ({why}). \
                 Pide a la usuaria que abra Rhino 7 con su modelo y vuelva a intentarlo."
            ),
            BridgeError::Timeout => write!(
                f,
                "Rhino no ha respondido a tiempo. Puede estar ocupado (un cálculo largo o un \
                 cuadro de diálogo abierto). Pide a la usuaria que mire Rhino."
            ),
            BridgeError::Remote { code, message } => write!(f, "[{code}] {message}"),
            BridgeError::Protocol(why) => write!(f, "Respuesta no válida del plugin: {why}"),
        }
    }
}

struct Connection {
    reader: BufReader<TcpStream>,
    writer: TcpStream,
    token: String,
}

pub struct Bridge {
    config: BridgeConfig,
    conn: Option<Connection>,
    next_id: u64,
}

impl Bridge {
    pub fn new(config: BridgeConfig) -> Self {
        Bridge { config, conn: None, next_id: 1 }
    }

    pub fn call(&mut self, method: &str, params: Value) -> Result<Value, BridgeError> {
        let id = self.next_id;
        self.next_id += 1;
        let reused = self.conn.is_some();
        match self.exchange(id, method, &params) {
            // Una conexión vieja puede estar muerta (Rhino reiniciado): reintenta una vez.
            Err(Failure::Dropped(_)) if reused => {
                self.conn = None;
                self.exchange(id, method, &params).map_err(Failure::into_error)
            }
            other => other.map_err(Failure::into_error),
        }
        .and_then(|resp| parse_response(id, resp))
    }

    fn exchange(&mut self, id: u64, method: &str, params: &Value) -> Result<Value, Failure> {
        if self.conn.is_none() {
            self.conn = Some(self.connect()?);
        }
        let conn = self.conn.as_mut().expect("connected");
        let req = json!({"id": id, "token": conn.token, "method": method, "params": params});
        let result = send_and_receive(conn, &req.to_string());
        if result.is_err() {
            self.conn = None;
        }
        result
    }

    fn connect(&self) -> Result<Connection, Failure> {
        let token = std::fs::read_to_string(&self.config.token_file)
            .map_err(|e| Failure::NotRunning(format!("sin token: {e}")))?
            .trim()
            .to_string();
        let addr = SocketAddr::from(([127, 0, 0, 1], self.config.port));
        let stream = TcpStream::connect_timeout(&addr, CONNECT_TIMEOUT)
            .map_err(|e| Failure::NotRunning(format!("puerto {}: {e}", self.config.port)))?;
        stream
            .set_read_timeout(Some(self.config.timeout))
            .map_err(|e| Failure::NotRunning(e.to_string()))?;
        let writer = stream.try_clone().map_err(|e| Failure::NotRunning(e.to_string()))?;
        Ok(Connection { reader: BufReader::new(stream), writer, token })
    }
}

enum Failure {
    NotRunning(String),
    Dropped(String),
    Timeout,
    Protocol(String),
}

impl Failure {
    fn into_error(self) -> BridgeError {
        match self {
            Failure::NotRunning(why) | Failure::Dropped(why) => BridgeError::NotRunning(why),
            Failure::Timeout => BridgeError::Timeout,
            Failure::Protocol(why) => BridgeError::Protocol(why),
        }
    }
}

fn send_and_receive(conn: &mut Connection, request: &str) -> Result<Value, Failure> {
    writeln!(conn.writer, "{request}")
        .and_then(|_| conn.writer.flush())
        .map_err(|e| Failure::Dropped(e.to_string()))?;
    let mut line = String::new();
    match conn.reader.read_line(&mut line) {
        Ok(0) => Err(Failure::Dropped("conexión cerrada".into())),
        Ok(_) => serde_json::from_str(&line).map_err(|e| Failure::Protocol(e.to_string())),
        Err(e) if matches!(e.kind(), io::ErrorKind::WouldBlock | io::ErrorKind::TimedOut) => {
            Err(Failure::Timeout)
        }
        Err(e) => Err(Failure::Dropped(e.to_string())),
    }
}

fn parse_response(id: u64, resp: Value) -> Result<Value, BridgeError> {
    if resp["id"] != json!(id) {
        return Err(BridgeError::Protocol(format!("id {} en lugar de {id}", resp["id"])));
    }
    if let Some(err) = resp.get("error") {
        return Err(BridgeError::Remote {
            code: err["code"].as_str().unwrap_or("internal").to_string(),
            message: err["message"].as_str().unwrap_or_default().to_string(),
        });
    }
    resp.get("result")
        .cloned()
        .ok_or_else(|| BridgeError::Protocol("sin result ni error".into()))
}
