# Upstream sources

- [Rust Anything by erkamyaman](https://github.com/erkamyaman/rust-anything/tree/50989ccfaad23989a3205a2cc788ab950d09ca5c/skills/rust-anything). [Project documentation](https://github.com/erkamyaman/rust-anything/tree/50989ccfaad23989a3205a2cc788ab950d09ca5c). [MIT license](rust-anything/LICENSE-MIT).
- [Fast Anything by EL4CTEO](https://github.com/EL4CTEO/fast-anything/tree/029942b822119bdbcb8a7762c59d257aec026a51/skills/fast-anything). [Project documentation](https://github.com/EL4CTEO/fast-anything/tree/029942b822119bdbcb8a7762c59d257aec026a51). [MIT license](fast-anything/LICENSE-MIT). [Apache 2.0 license](fast-anything/LICENSE-APACHE).

These snapshots include the full upstream skill folders. The upstream skill entry points are stored as `workflow.md` under their respective project names. The relative link from the Rust whole-app guide uses the local workflow filename. For links to upstream code and documentation that use `main`, consult the cited commit to check the contract for this snapshot.

## Bundled Windows x64 tools

The two executables in `bin/windows-x64/` were built from the corresponding commits above with their upstream Cargo.lock files, using `cargo build --release --locked --target x86_64-pc-windows-msvc` with rustc 1.99.1. The build remaps the local profile prefix to `/build` for Rust sources and `C:\BuildRoot` for MSVC C sources using /experimental:deterministic and /pathmap. The linker records the PDB basename through `/PDBALTPATH:%_PDB%`. The versions below are the package versions reported by those builds.

| Executable | Version | SHA-256 |
| --- | --- | --- |
| rust-anything.exe | 5.1.1 | d21cb0450399fa8dbc15a210943b6ac65505795c1c0cc4c22cbe4404eab54b37 |
| fast-anything.exe | 1.6.0 | 2d13af5c006049170935c1e6bd4be3f8252d7d0e975b267eec34bc132ded3543 |

Dependency notices are in [THIRD_PARTY_NOTICES.txt](THIRD_PARTY_NOTICES.txt). The Windows build uses the Rust 1.99.1 [standard library and its notices](rust-toolchain/COPYRIGHT-library.html).
