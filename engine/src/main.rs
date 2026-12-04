use clap::{Parser, ValueEnum};
use serde::Serialize;
use sha2::{Digest, Sha256};
use std::{
    collections::HashSet,
    fs::File,
    io::{self, BufRead, BufReader, Read},
    path::{Path, PathBuf},
};
use walkdir::WalkDir;

const BUFFER_SIZE: usize = 64 * 1024;

#[derive(Debug, Clone, ValueEnum)]
enum OutputFormat {
    Text,
    Json,
}

#[derive(Debug, Parser)]
#[command(
    name = "sentinel-scanner",
    version,
    about = "Read-only SHA-256 scanner prototype"
)]
struct Args {
    /// File or directory to scan.
    #[arg(long)]
    path: PathBuf,

    /// Optional local SHA-256 list (one digest per line).
    #[arg(long)]
    signatures: Option<PathBuf>,

    /// Output format.
    #[arg(long, value_enum, default_value_t = OutputFormat::Text)]
    format: OutputFormat,
}

#[derive(Debug, Clone, Copy, Serialize)]
#[serde(rename_all = "snake_case")]
enum Verdict {
    KnownSignatureMatch,
    NoLocalSignatureMatch,
    ScanError,
}

#[derive(Debug, Serialize)]
struct FileResult {
    path: String,
    sha256: Option<String>,
    verdict: Verdict,
    error: Option<String>,
}

#[derive(Debug, Serialize)]
struct ScanReport {
    product: &'static str,
    version: &'static str,
    scanned_files: usize,
    matches: usize,
    errors: usize,
    results: Vec<FileResult>,
    important_notice: &'static str,
}

fn load_signatures(path: Option<&Path>) -> io::Result<HashSet<String>> {
    let mut signatures = HashSet::new();
    let Some(path) = path else {
        return Ok(signatures);
    };

    let reader = BufReader::new(File::open(path)?);
    for (line_number, line) in reader.lines().enumerate() {
        let line = line?;
        let digest = line.trim().to_ascii_lowercase();
        if digest.is_empty() || digest.starts_with('#') {
            continue;
        }
        if digest.len() != 64 || !digest.bytes().all(|b| b.is_ascii_hexdigit()) {
            return Err(io::Error::new(
                io::ErrorKind::InvalidData,
                format!("invalid SHA-256 digest on line {}", line_number + 1),
            ));
        }
        signatures.insert(digest);
    }
    Ok(signatures)
}

fn sha256_file(path: &Path) -> io::Result<String> {
    let mut file = File::open(path)?;
    let mut hasher = Sha256::new();
    let mut buffer = [0_u8; BUFFER_SIZE];

    loop {
        let bytes_read = file.read(&mut buffer)?;
        if bytes_read == 0 {
            break;
        }
        hasher.update(&buffer[..bytes_read]);
    }

    Ok(format!("{:x}", hasher.finalize()))
}

fn scan_one(path: &Path, signatures: &HashSet<String>) -> FileResult {
    match sha256_file(path) {
        Ok(hash) => {
            let verdict = if signatures.contains(&hash) {
                Verdict::KnownSignatureMatch
            } else {
                Verdict::NoLocalSignatureMatch
            };
            FileResult {
                path: path.display().to_string(),
                sha256: Some(hash),
                verdict,
                error: None,
            }
        }
        Err(error) => FileResult {
            path: path.display().to_string(),
            sha256: None,
            verdict: Verdict::ScanError,
            error: Some(error.to_string()),
        },
    }
}

fn scan_path(path: &Path, signatures: &HashSet<String>) -> Vec<FileResult> {
    match std::fs::symlink_metadata(path) {
        Ok(metadata) if metadata.file_type().is_symlink() => {
            return vec![FileResult {
                path: path.display().to_string(),
                sha256: None,
                verdict: Verdict::ScanError,
                error: Some("symbolic links are not scanned".to_string()),
            }];
        }
        Err(error) => {
            return vec![FileResult {
                path: path.display().to_string(),
                sha256: None,
                verdict: Verdict::ScanError,
                error: Some(error.to_string()),
            }];
        }
        _ => {}
    }

    if path.is_file() {
        return vec![scan_one(path, signatures)];
    }

    if !path.is_dir() {
        return vec![FileResult {
            path: path.display().to_string(),
            sha256: None,
            verdict: Verdict::ScanError,
            error: Some("path is not a regular file or directory".to_string()),
        }];
    }

    let mut results = Vec::new();
    for entry in WalkDir::new(path).follow_links(false).into_iter() {
        match entry {
            Ok(entry) if entry.file_type().is_file() => {
                results.push(scan_one(entry.path(), signatures));
            }
            Ok(_) => {}
            Err(error) => {
                let error_path = error
                    .path()
                    .map(|p| p.display().to_string())
                    .unwrap_or_else(|| path.display().to_string());
                results.push(FileResult {
                    path: error_path,
                    sha256: None,
                    verdict: Verdict::ScanError,
                    error: Some(error.to_string()),
                });
            }
        }
    }
    results
}

fn make_report(results: Vec<FileResult>) -> ScanReport {
    let scanned_files = results.len();
    let matches = results
        .iter()
        .filter(|r| matches!(r.verdict, Verdict::KnownSignatureMatch))
        .count();
    let errors = results
        .iter()
        .filter(|r| matches!(r.verdict, Verdict::ScanError))
        .count();

    ScanReport {
        product: "Sentinel Scanner",
        version: env!("CARGO_PKG_VERSION"),
        scanned_files,
        matches,
        errors,
        results,
        important_notice: "No local signature match does NOT mean a file is safe. This prototype is not a production antivirus.",
    }
}

fn print_report(report: &ScanReport, format: OutputFormat) {
    match format {
        OutputFormat::Json => {
            println!(
                "{}",
                serde_json::to_string_pretty(report).expect("report serializes")
            );
        }
        OutputFormat::Text => {
            println!("Sentinel Scanner v{}", report.version);
            println!("Files processed: {}", report.scanned_files);
            println!("Known signature matches: {}", report.matches);
            println!("Scan errors: {}", report.errors);
            for result in &report.results {
                let label = match result.verdict {
                    Verdict::KnownSignatureMatch => "KNOWN SIGNATURE MATCH",
                    Verdict::NoLocalSignatureMatch => "NO LOCAL SIGNATURE MATCH",
                    Verdict::ScanError => "SCAN ERROR",
                };
                println!("[{label}] {}", result.path);
                if let Some(hash) = &result.sha256 {
                    println!("  SHA-256: {hash}");
                }
                if let Some(error) = &result.error {
                    println!("  Error: {error}");
                }
            }
            println!();
            println!("NOTICE: {}", report.important_notice);
        }
    }
}

fn main() {
    let args = Args::parse();
    let signatures = match load_signatures(args.signatures.as_deref()) {
        Ok(signatures) => signatures,
        Err(error) => {
            eprintln!("Could not load signature list: {error}");
            std::process::exit(2);
        }
    };

    let results = scan_path(&args.path, &signatures);
    let report = make_report(results);
    let has_errors = report.errors > 0;
    print_report(&report, args.format);

    if has_errors {
        std::process::exit(1);
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::io::Write;

    #[test]
    fn hashes_file_and_matches_known_digest() {
        let dir = tempfile::tempdir().unwrap();
        let file_path = dir.path().join("sample.txt");
        let mut file = File::create(&file_path).unwrap();
        file.write_all(b"sentinel test").unwrap();

        let hash = sha256_file(&file_path).unwrap();
        assert_eq!(
            hash,
            "169b77d99f510ef28dd33a52d72967a375854cabe69c2a0333a13ee4926183c5".to_string()
        );
    }

    #[test]
    fn invalid_signature_line_is_rejected() {
        let dir = tempfile::tempdir().unwrap();
        let path = dir.path().join("signatures.txt");
        std::fs::write(&path, "not-a-hash\n").unwrap();
        assert!(load_signatures(Some(&path)).is_err());
    }


    #[test]
    fn directory_scan_is_read_only_and_counts_files() {
        let dir = tempfile::tempdir().unwrap();
        let nested = dir.path().join("nested");
        std::fs::create_dir(&nested).unwrap();
        let first = dir.path().join("one.txt");
        let second = nested.join("two.txt");
        std::fs::write(&first, b"first sample").unwrap();
        std::fs::write(&second, b"second sample").unwrap();

        let before_first = std::fs::read(&first).unwrap();
        let before_second = std::fs::read(&second).unwrap();
        let results = scan_path(dir.path(), &HashSet::new());

        assert_eq!(results.len(), 2);
        assert!(results.iter().all(|r| matches!(
            r.verdict,
            Verdict::NoLocalSignatureMatch
        )));
        assert_eq!(std::fs::read(&first).unwrap(), before_first);
        assert_eq!(std::fs::read(&second).unwrap(), before_second);
    }

    #[cfg(unix)]
    #[test]
    fn directory_scan_does_not_follow_symbolic_links() {
        use std::os::unix::fs::symlink;

        let dir = tempfile::tempdir().unwrap();
        let outside = tempfile::tempdir().unwrap();
        let target = outside.path().join("target.txt");
        std::fs::write(&target, b"outside file").unwrap();
        let link = dir.path().join("linked.txt");
        symlink(&target, &link).unwrap();

        let results = scan_path(dir.path(), &HashSet::new());
        assert!(results.is_empty());
    }

    #[test]
    fn empty_signature_set_never_reports_a_detection() {
        let dir = tempfile::tempdir().unwrap();
        let path = dir.path().join("sample.bin");
        std::fs::write(&path, b"any bytes").unwrap();

        let results = scan_path(&path, &HashSet::new());
        assert_eq!(results.len(), 1);
        assert!(matches!(
            results[0].verdict,
            Verdict::NoLocalSignatureMatch
        ));
        assert!(results[0].sha256.is_some());
    }

    #[test]
    fn unmatched_file_is_not_called_safe() {
        let dir = tempfile::tempdir().unwrap();
        let path = dir.path().join("sample.txt");
        std::fs::write(&path, b"harmless").unwrap();
        let results = scan_path(&path, &HashSet::new());
        assert!(matches!(results[0].verdict, Verdict::NoLocalSignatureMatch));
    }
}
