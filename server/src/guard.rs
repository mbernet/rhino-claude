//! Filtro de scripts peligrosos. Protege contra accidentes (cerrar, guardar encima,
//! borrar archivos); no es una barrera de seguridad.

const FORBIDDEN_CALLS: &[&str] = &[
    "os.remove", "os.unlink", "os.rmdir", "os.removedirs", "shutil.rmtree", "shutil.move",
    "file.delete", "directory.delete", "rhinoapp.exit", "rhinodoc.open", "rhinodoc.new",
];

const FORBIDDEN_COMMANDS: &[&str] = &[
    "save", "saveas", "savesmall", "incrementalsave", "saveastemplate", "close", "exit",
    "quit", "new", "open", "purge",
];

/// Devuelve `Err` con el motivo si el script no debe ejecutarse.
pub fn check_script(code: &str) -> Result<(), String> {
    let lower = code.to_lowercase();
    if let Some(call) = FORBIDDEN_CALLS.iter().find(|c| lower.contains(*c)) {
        return Err(format!("El script usa `{call}`, que no está permitido."));
    }
    for start in ["command(", "runscript("] {
        for (pos, _) in lower.match_indices(start) {
            let rest = &lower[pos + start.len()..];
            if let Some(cmd) = first_command_word(rest)
                && FORBIDDEN_COMMANDS.contains(&cmd.as_str())
            {
                return Err(format!(
                    "El script lanza el comando de Rhino `{cmd}`, que no está permitido \
                     (guardar, cerrar, abrir o salir los hace la usuaria)."
                ));
            }
        }
    }
    Ok(())
}

/// Primera palabra del literal de texto que abre `rest`: `"_-Save _Enter"` → `save`.
fn first_command_word(rest: &str) -> Option<String> {
    let rest = rest.trim_start();
    let rest = rest.strip_prefix(['"', '\''])?;
    let word: String = rest
        .trim_start_matches(['_', '-', '!', ' '])
        .chars()
        .take_while(|c| c.is_alphanumeric())
        .collect();
    (!word.is_empty()).then_some(word)
}
