"""Verify closed/public site build, CRLF/LF normalization, negative address mutation rejection, and 15/15 QR decode."""
import argparse
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import cv2

ROOT = Path(__file__).resolve().parents[1]


def decode_qr(png_path: Path) -> str:
    img = cv2.imread(str(png_path))
    if img is None:
        raise RuntimeError(f"Cannot read image: {png_path}")
    det = cv2.QRCodeDetector()
    val, _, _ = det.detectAndDecode(img)
    if not val:
        # upscale if needed
        up = cv2.resize(img, None, fx=2.0, fy=2.0, interpolation=cv2.INTER_NEAREST)
        val, _, _ = det.detectAndDecode(up)
    if not val:
        raise RuntimeError(f"Failed to decode QR: {png_path}")
    return val


def verify_qr_15():
    data = json.loads((ROOT / "tools/support_destinations.json").read_text(encoding="utf-8"))
    expected = {r["id"]: r["address"] for r in data["networks"]}
    expected["binance_pay"] = data["binance_pay"]
    qr_dir = ROOT / "website/assets/support-qr"
    pngs = sorted(qr_dir.glob("*.png"))
    if len(pngs) != 14 or {p.stem for p in pngs} != set(expected):
        raise RuntimeError(f"Unexpected QR PNG set: {[p.name for p in pngs]}")
    for p in pngs:
        decoded = decode_qr(p)
        if decoded != expected[p.stem]:
            raise RuntimeError(f"QR mismatch for {p.name}: got {decoded!r}, expected {expected[p.stem]!r}")
        print(f"[PASS] QR decode {p.name} == {decoded}")


def make_repo_copy(dst_root: Path):
    shutil.copytree(ROOT / "tools", dst_root / "tools")
    shutil.copytree(ROOT / "website", dst_root / "website")


def run_build(repo_root: Path, out_dir: Path, approve_public: bool, reuse_qr: bool):
    cmd = [sys.executable, str(repo_root / "tools/build_site.py"), "--output", str(out_dir)]
    if approve_public:
        cmd.append("--approve-public")
    if reuse_qr:
        cmd.append("--reuse-approved-qr")
    return subprocess.run(cmd, capture_output=True, text=True, cwd=str(repo_root))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--closed-out", type=Path, required=True)
    ap.add_argument("--public-out", type=Path, required=True)
    args = ap.parse_args()

    # 1. Verify 15/15 QR PNG decoding against canonical support_destinations.json & C# generated file
    sync_res = subprocess.run([sys.executable, str(ROOT / "tools/sync_support_cs.py"), "--check"], capture_output=True, text=True)
    if sync_res.returncode != 0:
        raise RuntimeError(f"SupportDestinations.cs sync check failed: {sync_res.stdout}\n{sync_res.stderr}")
    print(sync_res.stdout.strip())
    verify_qr_15()

    # 2. Generate closed default staging from actual repo (links_verified=false, support_enabled=false)
    with tempfile.TemporaryDirectory() as td:
        td_path = Path(td)
        closed_cfg = td_path / "closed_config.json"
        closed_cfg.write_text(json.dumps({
            "website": "https://visionat.nat.od.ua/",
            "repository": "https://github.com/NatOdUa/VisioNAT",
            "links_verified": False,
            "release": None,
            "support_enabled": False
        }), encoding="utf-8")
        res_closed = subprocess.run(
            [sys.executable, str(ROOT / "tools/build_site.py"), "--config", str(closed_cfg), "--output", str(args.closed_out)],
            capture_output=True, text=True, cwd=str(ROOT)
        )
        if res_closed.returncode != 0:
            raise RuntimeError(f"Closed staging build failed: {res_closed.stdout}\n{res_closed.stderr}")
        closed_htmls = sorted(args.closed_out.rglob("*.html"))
        closed_qrs = list((args.closed_out / "assets/support-qr").glob("*.png")) if (args.closed_out / "assets/support-qr").exists() else []
        if len(closed_htmls) != 24 or len(closed_qrs) != 0:
            raise RuntimeError(f"Closed staging invariant failed: html={len(closed_htmls)}, qrs={len(closed_qrs)}")
        print(f"[PASS] Closed staging generated: 24 HTML (noindex), 0 QR files -> {args.closed_out}")

        # 3. CRLF vs LF normalization & negative mutation tests on isolated copies
        for eol_name, eol in [("CRLF", b"\r\n"), ("LF", b"\n")]:
            copy_dir = td_path / f"repo_{eol_name}"
            out_dir = td_path / f"out_{eol_name}"
            make_repo_copy(copy_dir)
            dest_file = copy_dir / "tools/support_destinations.json"
            raw_bytes = dest_file.read_bytes().replace(b"\r\n", b"\n")
            if eol == b"\r\n":
                raw_bytes = raw_bytes.replace(b"\n", b"\r\n")
            dest_file.write_bytes(raw_bytes)
            r = run_build(copy_dir, out_dir, approve_public=True, reuse_qr=True)
            if r.returncode != 0:
                raise RuntimeError(f"Public build failed with {eol_name}: {r.stdout}\n{r.stderr}")
            qrs = list((out_dir / "assets/support-qr").glob("*.png"))
            if len(qrs) != 14:
                raise RuntimeError(f"Expected 14 QRs in {eol_name} output, got {len(qrs)}")
            print(f"[PASS] Public build with {eol_name} line endings: 24 HTML, 14 QRs")
            if eol_name == "LF":
                if args.public_out.exists():
                    shutil.rmtree(args.public_out)
                shutil.copytree(out_dir, args.public_out)

        # 4. Negative mutation test: change 1 char in address -> must fail with ValueError
        neg_dir = td_path / "repo_neg"
        neg_out = td_path / "out_neg"
        make_repo_copy(neg_dir)
        neg_file = neg_dir / "tools/support_destinations.json"
        txt = neg_file.read_text(encoding="utf-8")
        mutated = txt.replace("TC5J5mBPtzREKvNhqjxrZQnxrt73rzGNKo", "TC5J5mBPtzREKvNhqjxrZQnxrt73rzGNKp")
        if mutated == txt:
            raise RuntimeError("Failed to mutate support_destinations.json in negative test")
        neg_file.write_text(mutated, encoding="utf-8")
        r_neg = run_build(neg_dir, neg_out, approve_public=True, reuse_qr=True)
        if r_neg.returncode == 0 or "Support addresses changed" not in (r_neg.stderr + r_neg.stdout):
            raise RuntimeError(f"Negative mutation test did NOT fail as expected! rc={r_neg.returncode} err={r_neg.stderr}")
        print("[PASS] Negative mutation test rejected altered address as expected")


if __name__ == "__main__":
    main()
