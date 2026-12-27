#!/usr/bin/env python3
"""Static site generator for https://visionat.nat.od.ua/ (12 languages, zero external CDNs)."""
import argparse, hashlib, html, json, re, shutil
from pathlib import Path

from build_support import generate as generate_support
from site_i18n import LANG_ORDER, LANGS

ROOT = Path(__file__).resolve().parents[1]
NAMES = [LANGS[c]["name"] for c in LANG_ORDER]
LANDING_MEDIA = (
    "hero_loop_en_16x9.webm",
    "hero_loop_en_16x9.mp4",
    "visionat_hero_poster_en.webp",
    "visionat_hero_poster_en.jpg",
)
PROMO_ASSETS = Path(r"C:\tarkgamma\v2\promo_video\assets")

GALLERY_MAP = {
    "compact_on": "compact_{ml}_on.png",
    "full_tokyo": "full_{ml}_tokyo_night.png",
    "full_steam": "full_{ml}_steam.png",
    "full_oled": "full_{ml}_oled.png",
    "full_nord": "full_{ml}_nord.png",
    "full_cyber": "full_{ml}_cyberpunk.png",
    "full_light": "full_{ml}_light.png",
    "full_glass": "full_{ml}_liquid_glass.png",
    "full_linear": "full_{ml}_linear.png",
    "adv": "adv_{ml}.png",
    "osd": "osd_{ml}.png",
    "flyout": "flyout_{ml}.png",
    "settings": "settings_{ml}.png",
    "info": "info_{ml}.png",
}


def esc(s) -> str:
    return html.escape(str(s), quote=True)


def render_support_modal_cards(data: dict, prefix: str, copy_lbl: str, open_lbl: str) -> str:
    cards = []
    bp = data["binance_pay"]
    cards.append(
        f'<article class="support-item">'
        f'<img src="{prefix}assets/support-qr/binance_pay.png" width="132" height="132" alt="QR — Binance Pay" loading="lazy">'
        f'<div class="support-title">Binance Pay</div>'
        f'<div class="support-addr">{esc(bp)}</div>'
        f'<a class="btn btn-secondary btn-sm" href="{esc(bp)}" target="_blank" rel="noopener noreferrer">{esc(open_lbl)}</a>'
        f'</article>'
    )
    for row in data["networks"]:
        rid = row["id"]
        addr = row["address"]
        cards.append(
            f'<article class="support-item">'
            f'<img src="{prefix}assets/support-qr/{esc(rid)}.png" width="132" height="132" alt="QR — {esc(row["network"])}" loading="lazy">'
            f'<div class="support-title">{esc(row["network"])}</div>'
            f'<div class="support-assets">{esc(row["assets"])}</div>'
            f'<div class="support-addr">{esc(addr)}</div>'
            f'<button type="button" class="btn btn-secondary btn-sm" data-copy="{esc(addr)}">{esc(copy_lbl)}</button>'
            f'</article>'
        )
    return "".join(cards)


def fmt_size(num_bytes: int) -> str:
    if num_bytes >= 1024 * 1024:
        return f"{num_bytes / (1024 * 1024):.2f} MB ({num_bytes:,} B)".replace(",", " ")
    return f"{round(num_bytes / 1024)} KB ({num_bytes:,} B)".replace(",", " ")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--config", type=Path, default=ROOT / "website/site_config.json")
    ap.add_argument("--assets-dir", type=Path)
    ap.add_argument("--media-dir", type=Path, help="Path to promo_video/v2 for hero loop, full demos & 2x DPR gallery.")
    ap.add_argument("--approve-public", action="store_true")
    ap.add_argument("--reuse-approved-qr", action="store_true")
    ap.add_argument("--output", type=Path, default=ROOT / "website")
    args = ap.parse_args()

    cfg = json.loads(args.config.read_text(encoding="utf-8"))
    web = cfg["website"]
    git = cfg["repository"]
    verified = cfg["links_verified"] is True
    rel = cfg.get("release")
    out = args.output.resolve()
    if web != "https://visionat.nat.od.ua/" or git != "https://github.com/NatOdUa/VisioNAT":
        raise SystemExit("Unexpected official base URL")
    support = cfg.get("support_enabled", False) is True
    if support and not verified:
        raise SystemExit("Support requires verified site links")
    if (verified or rel is not None or support) and not args.approve_public:
        raise SystemExit("Explicit --approve-public required")
    if rel and not verified:
        raise SystemExit("Verify repository and site before announcing any release")

    version = "none"
    assets = []
    local_assets = args.assets_dir is not None
    if rel is not None:
        version = rel["version"]
        if not re.fullmatch(r"(0|[1-9][0-9]{0,4})(\.(0|[1-9][0-9]{0,4})){2}", version):
            raise SystemExit("Invalid stable version")
        seen = set()
        for a in rel["assets"]:
            kind = a["kind"]
            ext = {"portable": ".zip", "setup": ".exe"}
            if kind not in ext or kind in seen:
                raise SystemExit("Invalid/duplicate asset kind")
            seen.add(kind)
            name = f"VisioNAT-{version}-windows-{kind}{ext[kind]}"
            sha_val = str(a.get("sha256", ""))
            size_val = a.get("size")
            if not re.fullmatch(r"[0-9a-fA-F]{64}", sha_val):
                raise SystemExit("Invalid sha256 for " + name)
            if not isinstance(size_val, int) or isinstance(size_val, bool) or size_val <= 0:
                raise SystemExit("Invalid size for " + name)
            if local_assets:
                p = args.assets_dir / name
                if not p.is_file() or p.is_symlink():
                    raise SystemExit("Missing release file " + name)
                size = p.stat().st_size
                sha = hashlib.sha256(p.read_bytes()).hexdigest()
                if sha.lower() != sha_val.lower() or size != size_val:
                    raise SystemExit("Hash/size mismatch " + name)
                assets.append((kind, name, p, sha, size))
            else:
                assets.append((kind, name, None, sha_val.lower(), size_val))
        if seen != {"portable", "setup"}:
            raise SystemExit("Both portable and setup assets required")

    if local_assets:
        for _, n, p, sha, _ in assets:
            dest = out / "downloads" / ("v" + version) / n
            if dest.exists() and hashlib.sha256(dest.read_bytes()).hexdigest() != sha:
                raise SystemExit("Refuse overwrite immutable release asset")

    out.mkdir(parents=True, exist_ok=True)
    (out / "updates").mkdir(exist_ok=True)
    (out / "assets").mkdir(exist_ok=True)
    for a in ["logo.svg", "favicon.ico", "style.css", "app.js", "compare_raw.webp"]:
        src = ROOT / "website/assets" / a
        dst = out / "assets" / a
        if src.is_file() and src.resolve() != dst.resolve():
            shutil.copy2(src, dst)

    (out / "assets/screenshots").mkdir(exist_ok=True)
    for image in ("compact.png", "full.png"):
        src = ROOT / "website/assets/screenshots" / image
        dst = out / "assets/screenshots" / image
        if src.resolve() != dst.resolve():
            shutil.copy2(src, dst)

    has_media = False
    has_rich_gallery = False
    demo_langs = set()
    if args.media_dir is not None:
        mdir = args.media_dir.resolve()
        land_dir = mdir / "landing"
        yt_dir = mdir / "youtube_github"
        if not all((land_dir / mf).is_file() for mf in LANDING_MEDIA):
            raise SystemExit("Missing landing media files in " + str(land_dir))
        (out / "assets/media").mkdir(exist_ok=True)
        for mf in LANDING_MEDIA:
            shutil.copy2(land_dir / mf, out / "assets/media" / mf)
        for code in ("en", "ru", "uk"):
            cand = yt_dir / f'VisioNAT_v{version if version != "none" else "2.4.0"}_{code}_16x9.mp4'
            if not cand.is_file():
                cand = yt_dir / f'VisioNAT_v{version if version != "none" else "2.4.2"}_{code}_16x9.mp4'
            if not cand.is_file():
                matches = sorted(yt_dir.glob(f'VisioNAT_v*_{code}_16x9.mp4'))
                cand = matches[-1] if matches else cand
            if cand.is_file():
                shutil.copy2(cand, out / "assets/media" / f"visionat_demo_{code}.mp4")
                demo_langs.add(code)
        has_media = True

        # Copy 2x DPR localized UI screenshots for the 3-tab gallery
        if PROMO_ASSETS.is_dir():
            ok_all = True
            for tmpl in GALLERY_MAP.values():
                for ml in ("en", "ru", "uk"):
                    fn = tmpl.format(ml=ml)
                    src = PROMO_ASSETS / fn
                    if src.is_file():
                        shutil.copy2(src, out / "assets/screenshots" / fn)
                    else:
                        ok_all = False
            has_rich_gallery = ok_all

    # Verify QR snapshot & generate /support/ pages first
    disp_ver = version if version != "none" else "2.4.2"
    generate_support(out, web, git, verified, support, LANG_ORDER, NAMES, indexable=bool(rel), reuse_approved_qr=args.reuse_approved_qr, version=disp_ver)
    support_data = json.loads((ROOT / "tools/support_destinations.json").read_text(encoding="utf-8")) if support else None

    for lang in LANG_ORDER:
        d = LANGS[lang]
        prefix = "" if lang == "en" else "../"
        path = out if lang == "en" else out / lang
        path.mkdir(exist_ok=True)
        canonical = web + ("" if lang == "en" else lang + "/")
        hreflangs = "".join(
            f'<link rel="alternate" hreflang="{c}" href="{esc(web + ("" if c == "en" else c + "/"))}">'
            for c in LANG_ORDER
        ) + f'<link rel="alternate" hreflang="x-default" href="{esc(web)}">'
        og_img = web + ("assets/media/visionat_hero_poster_en.jpg" if has_media else "assets/screenshots/full.png")
        ml = lang if lang in ("ru", "uk") else "en"

        lang_opts = "".join(
            f'<option value="{prefix}{"" if c == "en" else c + "/"}index.html"{" selected" if c == lang else ""}>{esc(LANGS[c]["short"] + " · " + LANGS[c]["name"])}</option>'
            for c in LANG_ORDER
        )
        nav_ids = ("#compare", "#gallery", "#features", "#safety", "#guide", "#downloads", "#faq")
        nav_html = "".join(f'<li><a href="{h}">{esc(lbl)}</a></li>' for h, lbl in zip(nav_ids, d["nav"]))
        badges_html = "".join(f"<li>{esc(b)}</li>" for b in d["badges"])

        # Hero right column: muted looping video when media_dir provided, crisp Full Mode UI preview otherwise
        if has_media:
            demo_ml = lang if lang in demo_langs else ("en" if "en" in demo_langs else "")
            watch_btn = ""
            if demo_ml:
                watch_btn = (
                    f'<button type="button" class="btn btn-secondary btn-sm" '
                    f'data-video-src="{prefix}assets/media/visionat_demo_{demo_ml}.mp4" '
                    f'data-video-poster="{prefix}assets/media/visionat_hero_poster_en.webp" '
                    f'data-title="{esc(d["demo_title"])}">▶ {esc(d["watch_demo"])}</button>'
                )
            hero_media = (
                f'<div class="hero-media">'
                f'<div class="video-frame">'
                f'<video autoplay muted loop playsinline preload="metadata" width="1280" height="720" '
                f'poster="{prefix}assets/media/visionat_hero_poster_en.webp" aria-label="{esc(d["hero_cap"])}">'
                f'<source src="{prefix}assets/media/hero_loop_en_16x9.webm" type="video/webm">'
                f'<source src="{prefix}assets/media/hero_loop_en_16x9.mp4" type="video/mp4">'
                f'</video></div>'
                f'<div class="media-bar"><span class="media-caption">{esc(d["hero_cap"])}</span>{watch_btn}</div>'
                f'</div>'
            )
            media_dialog_html = (
                f'<dialog id="media-dialog" class="nat-dialog dialog-wide" closedby="any" aria-labelledby="media-dialog-title">'
                f'<div class="dialog-head"><h2 id="media-dialog-title">{esc(d["demo_title"])}</h2>'
                f'<form method="dialog"><button type="submit" class="dialog-close">{esc(d["close_btn"])}</button></form></div>'
                f'<div class="dialog-body" id="media-dialog-body"></div></dialog>'
            )
        else:
            hero_media = (
                f'<div class="hero-media">'
                f'<div class="video-frame">'
                f'<img src="{prefix}assets/screenshots/full.png" width="580" height="740" alt="VisioNAT UI">'
                f'</div>'
                f'<div class="media-bar"><span class="media-caption">{esc(d["hero_cap"])}</span>'
                f'<a class="btn btn-secondary btn-sm" href="#compare">{esc(d["try_slider"])}</a></div>'
                f'</div>'
            )
            media_dialog_html = (
                f'<dialog id="media-dialog" class="nat-dialog dialog-wide" closedby="any" aria-labelledby="media-dialog-title">'
                f'<div class="dialog-head"><h2 id="media-dialog-title">{esc(d["demo_title"])}</h2>'
                f'<form method="dialog"><button type="submit" class="dialog-close">{esc(d["close_btn"])}</button></form></div>'
                f'<div class="dialog-body" id="media-dialog-body"></div></dialog>'
            )

        # Download URLs
        setup_asset = next((a for a in assets if a[0] == "setup"), None)
        port_asset = next((a for a in assets if a[0] == "portable"), None)
        if setup_asset and port_asset:
            def asset_url(n):
                return (prefix + "downloads/v" + version + "/" + n) if local_assets else (git + "/releases/download/v" + version + "/" + n)
            setup_url = asset_url(setup_asset[1])
            port_url = asset_url(port_asset[1])
            sums_url = (prefix + f"downloads/v{version}/SHA256SUMS_v{version}.txt") if local_assets else (git + f"/releases/download/v{version}/SHA256SUMS_v{version}.txt")
            hero_cta = (
                f'<a class="btn btn-primary" href="{esc(setup_url)}" rel="noopener noreferrer">{esc(d["cta_setup"])}</a>'
                f'<a class="btn btn-secondary" href="{esc(port_url)}" rel="noopener noreferrer">{esc(d["cta_portable"])}</a>'
                f'<a class="btn btn-ghost" href="#compare">{esc(d["try_slider"])}</a>'
            )
            scoop_cmd = "scoop bucket add natodua https://github.com/NatOdUa/scoop-bucket; scoop install natodua/visionat"
            dl_cards_html = (
                f'<article class="dl-card featured"><h3>{esc(d["dl_setup_title"])}</h3><p>{esc(d["dl_setup_desc"])}</p>'
                f'<div class="dl-meta">{esc(setup_asset[1])} · {esc(fmt_size(setup_asset[4]))}</div>'
                f'<a class="btn btn-primary" href="{esc(setup_url)}" rel="noopener noreferrer">{esc(d["dl_setup_cta"])}</a></article>'
                f'<article class="dl-card"><h3>{esc(d["dl_port_title"])}</h3><p>{esc(d["dl_port_desc"])}</p>'
                f'<div class="dl-meta">{esc(port_asset[1])} · {esc(fmt_size(port_asset[4]))}</div>'
                f'<a class="btn btn-secondary" href="{esc(port_url)}" rel="noopener noreferrer">{esc(d["dl_port_cta"])}</a></article>'
                f'<article class="dl-card"><h3>{esc(d["dl_pkg_title"])}</h3><p>{esc(d["dl_pkg_desc"])}</p>'
                f'<div class="dl-meta">scoop bucket add natodua https://github.com/NatOdUa/scoop-bucket<br>scoop install natodua/visionat</div>'
                f'<div class="dl-actions"><button type="button" class="btn btn-secondary" data-copy="{esc(scoop_cmd)}">{esc(d["copy_scoop"])}</button>'
                f'<a class="btn btn-ghost btn-sm" href="https://github.com/NatOdUa/scoop-bucket" target="_blank" rel="noopener noreferrer">{esc(d["dl_pkg_cta"])}</a></div></article>'
            )
            ps_cmd = f"Get-FileHash .\\{setup_asset[1]} -Algorithm SHA256"
            hash_box_html = (
                f'<div class="hash-box"><div class="hash-head"><strong>{esc(d["hash_title"])}</strong>'
                f'<div class="hash-actions"><button type="button" class="btn btn-secondary btn-sm" data-copy="{esc(ps_cmd)}">{esc(d["copy_ps"])}</button>'
                f'<a class="btn btn-ghost btn-sm" href="{esc(sums_url)}" target="_blank" rel="noopener noreferrer">SHA256SUMS_v{esc(version)}.txt</a></div></div>'
                f'<div class="hash-list"><div><span>{esc(setup_asset[1])}:</span> <code>{esc(setup_asset[3].upper())}</code></div>'
                f'<div><span>{esc(port_asset[1])}:</span> <code>{esc(port_asset[3].upper())}</code></div></div></div>'
            )
        else:
            hero_cta = (
                f'<a class="btn btn-primary" href="#downloads">{esc(d["cta_setup"])}</a>'
                f'<a class="btn btn-secondary" href="#compare">{esc(d["try_slider"])}</a>'
            )
            dl_cards_html = '<p class="notice">Public release pending verification.</p>'
            hash_box_html = ""

        # Interactive gallery tabs
        def render_gallery(items, eager=False):
            cards = []
            lazy_attr = "" if eager else ' loading="lazy"'
            for caption, key in items:
                if has_rich_gallery:
                    img_src = f"{prefix}assets/screenshots/{GALLERY_MAP[key].format(ml=ml)}"
                else:
                    fallback_fn = "compact.png" if key == "compact_on" else "full.png"
                    img_src = f"{prefix}assets/screenshots/{fallback_fn}"
                cards.append(
                    f'<figure class="shot-card">'
                    f'<button type="button" class="shot-trigger" data-lightbox="{esc(img_src)}" data-title="{esc(caption)}">'
                    f'<img src="{esc(img_src)}" alt="{esc(caption)}"{lazy_attr} width="640" height="480">'
                    f'</button><figcaption>{esc(caption)}</figcaption></figure>'
                )
            return "".join(cards)

        scenarios_html = "".join(
            f'<article class="scenario-card">'
            f'<div class="scenario-head"><span class="feature-icon" aria-hidden="true">{ico}</span><h3>{esc(title)}</h3></div>'
            f'<p>{esc(desc)}</p>'
            + (f'<ul class="scenario-chips">{"".join(f"<li>{esc(c)}</li>" for c in chips)}</ul>' if chips else "")
            + f'</article>'
            for ico, title, desc, chips in d["scen_cards"]
        )

        features_html = "".join(
            f'<article class="feature-card"><div class="feature-icon" aria-hidden="true">{ico}</div>'
            f'<h3>{esc(title)}</h3><p>{esc(desc)}</p></article>'
            for ico, title, desc in d["features"]
        )

        saf_head = f'<div class="compat-row compat-head"><div>{esc(d["saf_cols"][0])}</div><div>{esc(d["saf_cols"][1])}</div><div>{esc(d["saf_cols"][2])}</div></div>'
        saf_body = "".join(
            f'<div class="compat-row"><div class="compat-name">{esc(r[0])}</div><div class="compat-status">{esc(r[1])}</div><div class="compat-desc">{esc(r[2])}</div></div>'
            for r in d["saf_rows"]
        )

        g_tabs = "".join(
            f'<button type="button" class="tab-btn" role="tab" id="gtab-{i}" aria-controls="gpanel-{i}" aria-selected="{"true" if i == 0 else "false"}" tabindex="{"0" if i == 0 else "-1"}">{esc(lbl)}</button>'
            for i, lbl in enumerate(d["guide_tabs"])
        )
        g_panels = "".join(
            f'<div class="tab-panel guide-card" role="tabpanel" id="gpanel-{i}" aria-labelledby="gtab-{i}"{"" if i == 0 else " hidden"}>'
            f'<h3>{esc(title)}</h3><ol class="guide-list">'
            + "".join(f"<li>{esc(s)}</li>" for s in steps)
            + f'</ol><pre class="code-block"><code>{esc(cmd)}</code></pre></div>'
            for i, (title, steps, cmd) in enumerate(d["guide_items"])
        )

        faq_html = "".join(
            f'<details class="faq-item"><summary>{esc(q)}</summary><p>{esc(a)}</p></details>'
            for q, a in d["faqs"]
        )

        support_btn_html = ""
        support_dialog_html = ""
        if support and support_data is not None:
            support_btn_html = f'<button type="button" class="btn btn-primary btn-sm" data-open-support>♥ {esc(d["support_btn"])}</button>'
            modal_cards = render_support_modal_cards(support_data, prefix, d["copy_btn"], d["open_btn"])
            support_dialog_html = (
                f'<dialog id="support-dialog" class="nat-dialog dialog-wide" closedby="any" aria-labelledby="support-dialog-title">'
                f'<div class="dialog-head"><h2 id="support-dialog-title">{esc(d["support_btn"])}</h2>'
                f'<form method="dialog"><button type="submit" class="dialog-close">{esc(d["close_btn"])}</button></form></div>'
                f'<div class="dialog-body"><div class="support-warn">{esc(d["support_warn"])}</div>'
                f'<div class="support-grid">{modal_cards}</div></div></dialog>'
            )

        presets = d["cmp_presets"]
        page = f'''<!doctype html>
<html lang="{lang}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>{esc(d["title"])}</title>
  <meta name="description" content="{esc(d["desc"])}">
  <meta name="theme-color" content="#070b14">
  <meta name="referrer" content="no-referrer">
  {'' if rel else '<meta name="robots" content="noindex,nofollow">'}
  <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'self'; script-src 'self'; img-src 'self'; media-src 'self'; base-uri 'none'; form-action 'none'">
  <link rel="canonical" href="{esc(canonical)}">
  {hreflangs}
  <link rel="icon" type="image/x-icon" href="{prefix}assets/favicon.ico">
  <meta property="og:type" content="website">
  <meta property="og:site_name" content="VisioNAT">
  <meta property="og:locale" content="{esc(d["og_locale"])}">
  <meta property="og:title" content="{esc(d["title"])}">
  <meta property="og:description" content="{esc(d["desc"])}">
  <meta property="og:url" content="{esc(canonical)}">
  <meta property="og:image" content="{esc(og_img)}">
  <meta name="twitter:card" content="summary_large_image">
  <link rel="stylesheet" href="{prefix}assets/style.css?v={esc(disp_ver)}">
</head>
<body data-copied-text="{esc(d["copied"])}">
  <a class="skip-link" href="#main">{esc(d["skip"])}</a>

  <header class="site-header">
    <div class="container header-inner">
      <a class="brand" href="{prefix}{"" if lang == "en" else lang + "/"}index.html">
        <img src="{prefix}assets/logo.svg" alt="VisioNAT" width="32" height="32">
        <span>VisioNAT</span>
      </a>
      <nav aria-label="Main">
        <ul class="nav-links" id="nav-links">
          {nav_html}
        </ul>
      </nav>
      <div class="header-actions">
        <label class="sr-only" for="lang-select">Language</label>
        <select id="lang-select" class="lang-select" aria-label="Language">{lang_opts}</select>
        <a class="btn btn-ghost btn-sm header-github" href="{esc(git)}" target="_blank" rel="noopener noreferrer">{esc(d["cta_github"])}</a>
        <a class="btn btn-primary btn-sm header-dl" href="#downloads">{esc(d["nav"][5])}</a>
        <button type="button" class="mobile-menu-btn" id="mobile-menu-btn" aria-expanded="false" aria-controls="nav-links" aria-label="Menu">☰</button>
      </div>
    </div>
  </header>

  <main id="main">
    <section class="hero">
      <div class="container hero-grid">
        <div>
          <div class="hero-eyebrow">{esc(d["eyebrow"])}</div>
          <h1>{esc(d["h1"])}</h1>
          <p class="hero-sub">{esc(d["hero_sub"])}</p>
          <div class="hero-cta">{hero_cta}</div>
          <ul class="hero-badges">{badges_html}</ul>
        </div>
        {hero_media}
      </div>
    </section>

    <section class="section section-alt" id="compare">
      <div class="container">
        <div class="section-head">
          <span class="section-tag">{esc(d["cmp_tag"])}</span>
          <h2>{esc(d["cmp_h2"])}</h2>
          <p>{esc(d["cmp_p"])}</p>
        </div>
        <div class="compare-shell">
          <div class="compare-stage" id="compare-stage">
            <img class="compare-raw" id="compare-raw-img" src="{prefix}assets/compare_raw.webp" width="1280" height="720" alt="{esc(d["cmp_before"])}">
            <canvas class="compare-after" id="compare-canvas" width="960" height="540" aria-label="{esc(d["cmp_after"])}"></canvas>
            <span class="compare-badge before">{esc(d["cmp_before"])}</span>
            <span class="compare-badge after" id="compare-after-badge">{esc(d["cmp_after"])}</span>
            <input class="compare-range" id="compare-split" type="range" min="5" max="95" value="50" aria-label="{esc(d["cmp_tag"])}">
            <div class="compare-divider" aria-hidden="true"><div class="compare-handle">↔</div></div>
          </div>
          <div class="compare-controls">
            <div class="compare-deck">
              <div class="preset-row">
                <button type="button" class="preset-btn is-active" data-lut-preset="shadow">{esc(presets[0])}</button>
                <button type="button" class="preset-btn" data-lut-preset="tactical">{esc(presets[1])}</button>
                <button type="button" class="preset-btn" data-lut-preset="night">{esc(presets[2])}</button>
                <button type="button" class="preset-btn" data-lut-preset="standard">{esc(presets[3])}</button>
                <span class="compare-hint">{esc(d["cmp_hint"])}</span>
              </div>
              <div class="slider-grid">
                <label class="ctrl-box" for="lut-gamma">
                  <div class="ctrl-top"><span>{esc(d["cmp_gamma"])}</span><output id="out-gamma">1.68</output></div>
                  <input id="lut-gamma" type="range" min="0.80" max="2.40" step="0.02" value="1.68">
                </label>
                <label class="ctrl-box" for="lut-dark">
                  <div class="ctrl-top"><span>{esc(d["cmp_dark"])}</span><output id="out-dark">55%</output></div>
                  <input id="lut-dark" type="range" min="0" max="100" step="1" value="55">
                </label>
                <label class="ctrl-box" for="lut-kelvin">
                  <div class="ctrl-top"><span>{esc(d["cmp_kelvin"])}</span><output id="out-kelvin">6500K</output></div>
                  <input id="lut-kelvin" type="range" min="4500" max="6500" step="100" value="6500">
                </label>
              </div>
              <div class="ctrl-row">
                <label class="toggle-label" for="lut-scurve">
                  <input id="lut-scurve" type="checkbox" checked>
                  <span>{esc(d["cmp_scurve"])}</span>
                </label>
                <button type="button" class="btn btn-secondary btn-sm" id="copy-preset-code" data-copied-preset="{esc(d["cmp_code_copied"])}">{esc(d["cmp_copy_code"])}</button>
              </div>
            </div>
            <div class="lut-card">
              <div class="lut-card-head"><span>{esc(d["cmp_graph"])}</span><strong id="lut-graph-mode">S-Curve</strong></div>
              <canvas id="lut-graph-canvas" width="320" height="200" aria-hidden="true"></canvas>
            </div>
          </div>
        </div>
      </div>
    </section>

    <section class="section" id="scenarios">
      <div class="container">
        <div class="section-head">
          <span class="section-tag">{esc(d["scen_tag"])}</span>
          <h2>{esc(d["scen_h2"])}</h2>
          <p>{esc(d["scen_p"])}</p>
        </div>
        <div class="scenarios-grid">{scenarios_html}</div>
        <p class="scenario-note">{esc(d["scen_note"])}</p>
      </div>
    </section>

    <section class="section section-alt" id="gallery">
      <div class="container" data-tabs>
        <div class="section-head">
          <span class="section-tag">{esc(d["gal_tag"])}</span>
          <h2>{esc(d["gal_h2"])}</h2>
          <p>{esc(d["gal_p"])}</p>
        </div>
        <div class="tabs" role="tablist" aria-label="{esc(d["gal_tag"])}">
          <button type="button" class="tab-btn" role="tab" id="tab-modes" aria-controls="panel-modes" aria-selected="true" tabindex="0">{esc(d["gal_tabs"][0])}</button>
          <button type="button" class="tab-btn" role="tab" id="tab-themes" aria-controls="panel-themes" aria-selected="false" tabindex="-1">{esc(d["gal_tabs"][1])}</button>
          <button type="button" class="tab-btn" role="tab" id="tab-settings" aria-controls="panel-settings" aria-selected="false" tabindex="-1">{esc(d["gal_tabs"][2])}</button>
        </div>
        <div class="tab-panel" role="tabpanel" id="panel-modes" aria-labelledby="tab-modes">
          <div class="gallery-grid">{render_gallery(d["gal_modes"], eager=True)}</div>
        </div>
        <div class="tab-panel" role="tabpanel" id="panel-themes" aria-labelledby="tab-themes" hidden>
          <div class="gallery-grid">{render_gallery(d["gal_themes"], eager=False)}</div>
        </div>
        <div class="tab-panel" role="tabpanel" id="panel-settings" aria-labelledby="tab-settings" hidden>
          <div class="gallery-grid">{render_gallery(d["gal_settings"], eager=False)}</div>
        </div>
      </div>
    </section>

    <section class="section" id="features">
      <div class="container">
        <div class="section-head">
          <span class="section-tag">{esc(d["feat_tag"])}</span>
          <h2>{esc(d["feat_h2"])}</h2>
          <p>{esc(d["feat_p"])}</p>
        </div>
        <div class="bento-grid">{features_html}</div>
        <div class="bench-strip" aria-label="{esc(d["bench_aria"])}">
          <div class="bench-card"><div class="bench-val">664 KB</div><div class="bench-lbl">{esc(d["bench_exe"])}</div></div>
          <div class="bench-card"><div class="bench-val">481 ms</div><div class="bench-lbl">{esc(d["bench_start"])}</div></div>
          <div class="bench-card"><div class="bench-val">28.8 MB</div><div class="bench-lbl">{esc(d["bench_ram"])}</div></div>
          <div class="bench-card"><div class="bench-val">0.0%</div><div class="bench-lbl">{esc(d["bench_cpu"])}</div></div>
        </div>
      </div>
    </section>

    <section class="section section-alt" id="safety">
      <div class="container">
        <div class="section-head">
          <span class="section-tag">{esc(d["saf_tag"])}</span>
          <h2>{esc(d["saf_h2"])}</h2>
          <p>{esc(d["saf_p"])}</p>
        </div>
        <div class="compat-grid">{saf_head}{saf_body}</div>
      </div>
    </section>

    <section class="section" id="guide">
      <div class="container" data-tabs>
        <div class="section-head">
          <span class="section-tag">{esc(d["guide_tag"])}</span>
          <h2>{esc(d["guide_h2"])}</h2>
          <p>{esc(d["guide_p"])}</p>
        </div>
        <div class="tabs" role="tablist" aria-label="{esc(d["guide_tag"])}">{g_tabs}</div>
        {g_panels}
      </div>
    </section>

    <section class="section section-alt" id="downloads">
      <div class="container">
        <div class="section-head">
          <span class="section-tag">{esc(d["dl_tag"])}</span>
          <h2>{esc(d["dl_h2"])}</h2>
          <p>{esc(d["dl_p"])}</p>
        </div>
        <div class="download-grid">{dl_cards_html}</div>
        {hash_box_html}
      </div>
    </section>

    <section class="section" id="faq">
      <div class="container">
        <div class="section-head">
          <span class="section-tag">{esc(d["faq_tag"])}</span>
          <h2>{esc(d["faq_h2"])}</h2>
        </div>
        <div class="faq-list">{faq_html}</div>
      </div>
    </section>
  </main>

  <footer class="site-footer">
    <div class="container footer-inner">
      <div class="footer-left">
        <strong>VisioNAT v{esc(disp_ver)} • NAT (nertyog)</strong>
        <span>{esc(d["footer_note"])}</span>
        <span class="footer-contact"><a href="https://nat.od.ua/" target="_blank" rel="noopener noreferrer">nat.od.ua</a> · <a href="mailto:info@nat.od.ua">info@nat.od.ua</a></span>
      </div>
      <div class="footer-links">
        <a href="{esc(git)}/releases" target="_blank" rel="noopener noreferrer">{esc(d["github_rel"])}</a>
        <a href="{esc(git)}/issues" target="_blank" rel="noopener noreferrer">{esc(d["issues_lbl"])}</a>
        <a href="{esc(git)}" target="_blank" rel="noopener noreferrer">{esc(d["source_code"])}</a>
        <a href="support/index.html">{esc(d["support_page_link"])}</a>
        {support_btn_html}
      </div>
    </div>
  </footer>

  {media_dialog_html}
  {support_dialog_html}
  <div id="nat-toast" class="toast" role="status" aria-live="polite" hidden></div>
  <script src="{prefix}assets/app.js?v={esc(disp_ver)}" defer></script>
</body>
</html>
'''
        (path / "index.html").write_text(page, encoding="utf-8")

    if assets and local_assets:
        d_dir = out / "downloads" / ("v" + version)
        d_dir.mkdir(parents=True, exist_ok=True)
        for _, n, p, _, _ in assets:
            dest = d_dir / n
            if dest.exists() and hashlib.sha256(dest.read_bytes()).hexdigest() != hashlib.sha256(p.read_bytes()).hexdigest():
                raise SystemExit("Refuse overwrite immutable release asset")
            if p.resolve() != dest.resolve():
                shutil.copy2(p, dest)
        (d_dir / f"SHA256SUMS_v{version}.txt").write_text("".join(h.upper() + "  " + n + "\n" for _, n, _, h, _ in assets), encoding="ascii")

    tmp = out / "updates/stable.tmp"
    tmp.write_bytes(f"VISIONAT-UPDATE-1\nstable={version}\n".encode("ascii"))
    tmp.replace(out / "updates/stable.txt")
    (out / "robots.txt").write_text("User-agent: *\n" + (f"Allow: /\nSitemap: {web}sitemap.xml\n" if rel else "Disallow: /\n"), encoding="ascii")
    if rel:
        (out / "sitemap.xml").write_text(
            '<?xml version="1.0" encoding="UTF-8"?><urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">'
            + "".join(f'<url><loc>{esc(web + ("" if l == "en" else l + "/"))}</loc></url>' for l in LANG_ORDER)
            + "</urlset>",
            encoding="utf-8",
        )
    else:
        sm = out / "sitemap.xml"
        if sm.exists():
            sm.unlink()
    print("Generated", len(LANG_ORDER), "languages; stable=", version, "; media=", has_media, "; rich_gallery=", has_rich_gallery, "; demos=", sorted(demo_langs))


if __name__ == "__main__":
    main()
