"""Verify all relative markdown links in Portable ZIP resolve to packaged files."""
import re
import sys
import zipfile
from pathlib import Path, PurePosixPath

LINK_RE = re.compile(r'\[[^\]]+\]\(([^)#\s]+)(?:#[^)]*)?\)')


def main():
    zip_path = Path(sys.argv[1])
    with zipfile.ZipFile(zip_path, 'r') as zf:
        names = {n.replace('\\', '/') for n in zf.namelist() if not n.endswith('/')}
        md_files = sorted(n for n in names if n == 'README.md' or n.startswith('README.') or n.startswith('docs/USER_GUIDE'))
        checked = 0
        missing = []
        for md in md_files:
            text = zf.read(md).decode('utf-8')
            parent = PurePosixPath(md).parent
            for target in LINK_RE.findall(text):
                if target.startswith(('http://', 'https://', 'mailto:')):
                    continue
                resolved = (parent / target).as_posix()
                # normalize .. segments
                parts = []
                for p in resolved.split('/'):
                    if p in ('', '.'):
                        continue
                    elif p == '..':
                        if parts:
                            parts.pop()
                    else:
                        parts.append(p)
                norm = '/'.join(parts)
                checked += 1
                if norm not in names:
                    missing.append((md, target, norm))
        print(f"Checked {checked} relative links across {len(md_files)} markdown docs in {zip_path.name}")
        for md, tgt, norm in missing:
            print(f"[FAIL] {md} -> {tgt} (resolved '{norm}' missing from Portable ZIP)")
        if missing:
            raise SystemExit(1)
        print("[PASS] All relative documentation links resolve inside Portable ZIP")


if __name__ == '__main__':
    main()
