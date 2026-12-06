use std::{fs, path::PathBuf};
use std::time::{SystemTime, UNIX_EPOCH};

struct Fixture(PathBuf);
impl Fixture {
    fn new() -> Self {
        let nonce = SystemTime::now().duration_since(UNIX_EPOCH).unwrap().as_nanos();
        let base = std::env::var_os("DAOZAI_DATA_DIR").map(PathBuf::from).unwrap_or_else(std::env::temp_dir);
        let dir = base.join(format!("personal-staging-{nonce}"));
        fs::create_dir(&dir).unwrap();
        std::env::set_var("DAOZAI_DATA_DIR", &dir);
        Self(dir)
    }
}
impl Drop for Fixture {
    fn drop(&mut self) {
        for name in ["staging.json", "shelf.txt", "removed.txt"] {
            let _ = fs::remove_file(self.0.join(name));
        }
        let _ = fs::remove_dir(&self.0);
    }
}

#[test]
fn legacy_personal_staging_does_not_load_the_retired_path_list() {
    let root = Fixture::new();
    let old_path = root.0.join("removed.txt");
    fs::write(&old_path, "old sample").unwrap();
    fs::write(root.0.join("shelf.txt"), format!("{}\n", old_path.display())).unwrap();
    fs::write(root.0.join("staging.json"), r#"{"migrated":true,"entries":[]}"#).unwrap();
    let loaded = daozai::model::Shelf::load();
    assert!(loaded.items().is_empty(), "the already-cleared personal shelf must remain empty after upgrade");
}
