"""Build typed Release artifacts OUTSIDE the source checkout; never install or publish."""
from __future__ import annotations
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
SOURCE_PROJECTS = tuple(p.name for p in sorted(ROOT.iterdir()) if p.is_dir()
                        and not p.name.startswith('.') and (p / 'README.md').is_file()
                        and (p / 'INSTALL.md').is_file())
UPSTREAM_RELEASE_PROJECTS = {'codegraph'}
PROJECTS = tuple(name for name in SOURCE_PROJECTS if name not in UPSTREAM_RELEASE_PROJECTS)
EXCLUDED = {'delivery', 'packages', '.git', '.venv', 'venv', 'node_modules', '.next',
            '__pycache__', '.pytest_cache', '.mypy_cache', '.ruff_cache', '.downloads',
            '.runtime', '.npm-cache', 'target', 'dist'}
ARTIFACT_SUFFIXES = {'.exe', '.dll', '.zip', '.tgz', '.whl', '.pyc'}
COMMON = {'INSTALL.md', 'LICENSE', 'LICENSE.md', 'THIRD_PARTY.md', 'THIRD_PARTY_NOTICES.md'}
AGENT_DESKTOP_SOURCE_ALIAS = Path('agent-desktop/source/.claude')
RUNTIME = {
    'agent-desktop': (),
    'today-todo': ('server.js', 'package.json', 'public/', 'start.bat', 'assets/app.ico'),
    'pi-task-notify': ('package.json', 'extensions/'),
    'dca-calculator': ('backend/app/', 'backend/requirements.txt', 'backend/requirements-runtime.txt', 'runtime/'),
    'libretv': ('runtime/', 'profile/defaults.json'),
    'flyingmouse-format': ('release-installer/',),
    'yt-dlp': ('restore.py', 'assets.json', 'profile/', 'prepare.cmd'),
    'windows-mcp': ('restore.py', 'assets.json', 'profile/', 'prepare.cmd'),
    'rea': ('restore.py', 'assets.json', 'profile/', 'prepare.cmd'),
    'translate-ocr': ('README.md', 'licenses/'),
    'skills': ('README.md', 'Humanizer-zh/SKILL.md', 'Humanizer-zh/LICENSE',
               'Humanizer-zh/README.md', 'Humanizer-zh/CHANGELOG.md', 'Humanizer-zh/references/',
               'clean-agent-tmp/', 'grilling/', 'playwright-cli/', 'sync-zyd-vibe-lab/', 'teach/', 'rufast-anything/SKILL.md',
               'rufast-anything/agents/', 'rufast-anything/references/'),
}
RUFAST_WINDOWS_TOOLS = {
    'rust-anything.exe': 'd21cb0450399fa8dbc15a210943b6ac65505795c1c0cc4c22cbe4404eab54b37',
    'fast-anything.exe': '2d13af5c006049170935c1e6bd4be3f8252d7d0e975b267eec34bc132ded3543',
}
DATE = (2026, 11, 5, 0, 0, 0)

def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()

def verify_agent_desktop_source_alias(path: Path) -> None:
    """Check the upstream source-only alias on both native and text checkouts."""
    linked = path.is_symlink()
    attrs = getattr(path.lstat(), 'st_file_attributes', 0)
    target = path.with_name('.agents')
    if linked:
        valid_alias = path.readlink() == Path('.agents')
    else:
        valid_alias = path.is_file() and not attrs & 0x400 and path.read_bytes() == b'.agents'
    if (not valid_alias or not target.is_dir() or target.is_symlink()
            or getattr(target.lstat(), 'st_file_attributes', 0) & 0x400):
        raise ValueError('Invalid agent-desktop source alias; expected the sibling .agents directory')

def source_files(project: Path):
    if (ROOT / '.git').exists():
        result = subprocess.run(['git', 'ls-files', '--cached', '--others', '--exclude-standard', '-z', '--', project.name],
                                cwd=ROOT, check=True, capture_output=True)
        paths = sorted({ROOT / name for name in result.stdout.decode('utf-8').split('\0') if name})
    else:
        paths = sorted(project.rglob('*'))
    for path in paths:
        relative = path.relative_to(project)
        if path == ROOT / AGENT_DESKTOP_SOURCE_ALIAS:
            verify_agent_desktop_source_alias(path)
            continue
        if set(relative.parts) & EXCLUDED or relative.parts[:2] == ('frontend', 'out'):
            continue
        if path.is_symlink() or (path.exists() and getattr(path.lstat(), 'st_file_attributes', 0) & 0x400):
            raise ValueError(f'Linked source entry: {relative}')
        if not path.is_file() or path.suffix in {'.pyc', '.tsbuildinfo'} or path.name == 'next-env.d.ts':
            continue
        if path.name.startswith('.env') and path.name != '.env.example':
            raise ValueError(f'Private environment file: {relative}')
        yield path

def verify(project: Path) -> None:
    """Enforce source-only Git contents without requiring local build output."""
    for path in source_files(project):
        if path.suffix.lower() in ARTIFACT_SUFFIXES:
            raise ValueError(f'Build artifact in source checkout: {path.relative_to(ROOT)}')
    if (ROOT / '.git').exists():
        result = subprocess.run(['git', 'ls-files', '-z', '--', project.name],
                                cwd=ROOT, capture_output=True, check=True)
        for name in result.stdout.decode('utf-8').split('\0'):
            if name and (ROOT / name).exists() and set(Path(name).parts) & {'delivery', 'packages', 'target', 'dist'}:
                raise ValueError(f'Generated artifact directory still tracked: {name}')

def runtime_entries(name: str) -> dict[str, bytes]:
    entries = {}
    for path in source_files(ROOT / name):
        relative = path.relative_to(ROOT / name).as_posix()
        if relative not in COMMON and not any(relative == rule or (rule.endswith('/') and relative.startswith(rule))
                                               for rule in RUNTIME[name]):
            continue
        if '/tests/' in '/' + relative or '/test/' in '/' + relative:
            continue
        output = relative.removeprefix('runtime/').removeprefix('release-installer/')
        if name == 'libretv' and relative == 'profile/defaults.json':
            output = 'defaults.json'
        entries[output] = path.read_bytes()
    return entries

def add_prepared(entries: dict[str, bytes], directory: Path, prefix: str = '') -> None:
    if not directory.is_dir():
        raise ValueError(f'Prepared production build missing: {directory}')
    for path in sorted(directory.rglob('*')):
        if path.is_symlink() or getattr(path.lstat(), 'st_file_attributes', 0) & 0x400:
            raise ValueError('Linked production entry')
        if path.is_file():
            relative = path.relative_to(directory)
            if any(part in {'cache', '__pycache__'} for part in relative.parts) or path.name.startswith('.env'):
                continue
            key = prefix + relative.as_posix()
            if key in entries:
                raise ValueError(f'Duplicate runtime entry: {key}')
            entries[key] = path.read_bytes()

def write_zip(path: Path, name: str, entries: dict[str, bytes]) -> None:
    if len({key.casefold() for key in entries}) != len(entries):
        raise ValueError('Case-colliding runtime paths')
    with zipfile.ZipFile(path, 'w', zipfile.ZIP_DEFLATED) as archive:
        for relative, data in sorted(entries.items()):
            info = zipfile.ZipInfo(name + '/' + relative, DATE)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o100644 << 16
            archive.writestr(info, data)

def build(name: str, output: Path, prepared: Path | None = None, installer: Path | None = None) -> list[dict]:
    output = output.resolve()
    if output.is_relative_to(ROOT.resolve()):
        raise ValueError('Release output must be outside the source checkout')
    destination = output / name
    destination.mkdir(parents=True, exist_ok=True)
    if name == 'daozai':
        if installer is None or sha256(installer.read_bytes()) != '93d97608db5abc0fcab00b4632b2ec1c3c9412faa6d397be0a81ea6e25d0341c':
            raise ValueError('Pass --installer with the verified personal installer')
        target = destination / 'Daozai-Setup-v0.6.74-x64.exe'
        target.write_bytes(installer.read_bytes())
        artifacts = [target]
    elif name == 'graduation-thesis-workflow':
        spec = importlib.util.spec_from_file_location('thesis_packaging', ROOT / name / 'scripts/package.py')
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        records = module.build(destination)
        artifacts = [destination / record['file'] for record in records]
        (destination / 'checksums.json').unlink()
    else:
        entries = runtime_entries(name)
        if name == 'agent-desktop':
            if prepared is None:
                raise ValueError('Pass --prepared with the verified agent-desktop Windows executable')
            executable = prepared / name / 'agent-desktop.exe'
            if executable.is_symlink() or getattr(executable.lstat(), 'st_file_attributes', 0) & 0x400:
                raise ValueError('Linked agent-desktop executable')
            binary = executable.read_bytes()
            lock = json.loads((ROOT / name / 'upstream.json').read_text(encoding='utf-8'))
            if not binary.startswith(b'MZ') or sha256(binary) != lock['windows_x64']['executable_sha256']:
                raise ValueError('agent-desktop executable does not match the upstream lock')
            entries['agent-desktop.exe'] = binary
            entries['LICENSE'] = (ROOT / name / 'source/LICENSE').read_bytes()
        if name in {'dca-calculator', 'libretv'} and prepared is None:
            raise ValueError('Pass --prepared with the production web builds')
        if name == 'dca-calculator':
            add_prepared(entries, prepared / name / 'frontend/out', 'frontend/out/')
        if name == 'libretv':
            add_prepared(entries, prepared / name / '.next/standalone')
            add_prepared(entries, prepared / name / '.next/static', '.next/static/')
            add_prepared(entries, ROOT / name / 'source/public', 'public/')
            entries['LICENSE'] = (ROOT / name / 'source/LICENSE').read_bytes()
        if name == 'skills':
            if prepared is None:
                raise ValueError('Pass --prepared with the verified Rufast Windows executables')
            tools_dir = prepared / name / 'bin/windows-x64'
            for filename, expected in RUFAST_WINDOWS_TOOLS.items():
                executable = tools_dir / filename
                if not executable.is_file():
                    raise ValueError(f'Missing prepared Rufast executable: {filename}')
                if any(path.is_symlink() or getattr(path.lstat(), 'st_file_attributes', 0) & 0x400
                       for path in (executable, tools_dir, tools_dir.parent, tools_dir.parent.parent)):
                    raise ValueError(f'Linked Rufast executable or parent: {filename}')
                binary = executable.read_bytes()
                if not binary.startswith(b'MZ') or sha256(binary) != expected:
                    raise ValueError(f'Rufast executable does not match its SHA-256 lock: {filename}')
                entries[f'rufast-anything/bin/windows-x64/{filename}'] = binary
        if name == 'translate-ocr':
            if prepared is None:
                raise ValueError('Pass --prepared with the translate-ocr Windows x64 publish output')
            add_prepared(entries, prepared / name)
            required = {'TranslateOcr.exe', 'TranslateOcr.dll', 'coreclr.dll', 'wpfgfx_cor3.dll',
                        'Sdcb.SimdPaddleOCR.Models.ChineseV6Small.dll',
                        'licenses/dotnet/LICENSE.txt', 'licenses/dotnet/ThirdPartyNotices.txt'}
            if missing := required - entries.keys():
                raise ValueError(f'translate-ocr publish output missing: {sorted(missing)}')
            if (not entries['TranslateOcr.exe'].startswith(b'MZ') or
                    any(key.split('/')[0].casefold() in {'data', 'logs'} for key in entries)):
                raise ValueError('Expected a clean, self-contained translate-ocr Windows publish output')
        filename = 'skills.zip' if name == 'skills' else name + '-windows.zip'
        target = destination / filename
        write_zip(target, name, entries)
        artifacts = [target]
    records = [{'name': p.name, 'bytes': p.stat().st_size, 'sha256': sha256(p.read_bytes())} for p in artifacts]
    (destination / 'SHA256SUMS.txt').write_text(''.join(f"{r['sha256']}  {r['name']}\n" for r in records),
                                              encoding='utf-8', newline='\n')
    print(f'PASS {name}: {len(artifacts)} runtime artifact(s), outside checkout')
    return records

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--project', choices=PROJECTS, action='append')
    parser.add_argument('--prepared', type=Path)
    parser.add_argument('--installer', type=Path)
    parser.add_argument('--update-catalog', action='store_true')
    args = parser.parse_args()
    catalog = json.loads((ROOT / 'releases.json').read_text(encoding='utf-8'))
    for name in args.project or PROJECTS:
        records = build(name, args.output, args.prepared, args.installer)
        if args.update_catalog:
            checksum = args.output / name / 'SHA256SUMS.txt'
            records.append({'name': checksum.name, 'bytes': checksum.stat().st_size, 'sha256': sha256(checksum.read_bytes())})
            catalog['projects'][name]['assets'] = records
    if args.update_catalog:
        (ROOT / 'releases.json').write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + '\n',
                                           encoding='utf-8', newline='\n')

if __name__ == '__main__':
    main()
