//! Plugin de Rhino falso: escucha en un puerto libre y responde con una función.
#![allow(dead_code)]
use serde_json::Value;
use std::io::{BufRead, BufReader, Write};
use std::net::TcpListener;
use std::path::PathBuf;
use std::sync::mpsc;

pub struct FakeRhino {
    pub port: u16,
    pub token_file: PathBuf,
    pub requests: mpsc::Receiver<Value>,
}

/// `reply` recibe cada petición y devuelve la línea de respuesta (o None para colgar
/// sin responder). `close_after_each` cierra la conexión tras cada respuesta.
pub fn fake_rhino<F>(token: &str, close_after_each: bool, reply: F) -> FakeRhino
where
    F: Fn(&Value) -> Option<Value> + Send + 'static,
{
    let listener = TcpListener::bind("127.0.0.1:0").unwrap();
    let port = listener.local_addr().unwrap().port();
    let dir = std::env::temp_dir().join(format!("rhino-claude-test-{port}"));
    std::fs::create_dir_all(&dir).unwrap();
    let token_file = dir.join("token.txt");
    std::fs::write(&token_file, token).unwrap();
    let (tx, rx) = mpsc::channel();
    std::thread::spawn(move || {
        for stream in listener.incoming() {
            let Ok(stream) = stream else { return };
            let mut writer = stream.try_clone().unwrap();
            for line in BufReader::new(stream).lines() {
                let Ok(line) = line else { break };
                let req: Value = serde_json::from_str(&line).unwrap();
                let _ = tx.send(req.clone());
                match reply(&req) {
                    Some(resp) => {
                        writeln!(writer, "{resp}").unwrap();
                    }
                    None => std::thread::park(),
                }
                if close_after_each {
                    break;
                }
            }
        }
    });
    FakeRhino { port, token_file, requests: rx }
}
