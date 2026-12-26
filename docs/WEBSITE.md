# Static Website & Publishing

Official website URL: `https://visionat.nat.od.ua/` (served statically via Nginx / NPM Let's Encrypt SSL + Cloudflare DNS; GitHub Pages is not used). The site uses static HTML, CSS, local SVG/ICO/PNG screenshots, self-hosted hero video (`assets/media/hero_loop_en_16x9.webm` / `.mp4` with WebP poster) + on-demand full sound demos (`assets/media/visionat_demo_{en,ru,uk}.mp4`), and a tiny zero-dependency `assets/app.js` script to respect `prefers-reduced-motion`, handle light-dismiss fallback, and power native `<dialog closedby="any">` video and offline QR modals — no backend, database, cookies, analytics, form submissions, CDN dependencies, or remote fonts. Main pages enforce CSP `default-src 'none'; style-src 'self'; script-src 'self'; img-src 'self'; media-src 'self'; base-uri 'none'; form-action 'none'`.

12 equivalent localized landing pages (EN at `/`, RU `/ru/`, UK `/uk/`, DE, FR, ES, PT, PL, IT, ZH, JA, KO) include canonical and `hreflang` tags; the visible language switcher uses plain links. In-app website and support links resolve to the selected UI language. Full technical documentation remains in the GitHub repository (`https://github.com/NatOdUa/VisioNAT`).

## Local preview
From the repo root (without committing video binaries into Git):

```bash
python tools/build_site.py --approve-public --reuse-approved-qr --media-dir C:\tarkgamma\v2\promo_video\v2 --output site-preview
python -m http.server 8080 --bind 127.0.0.1 --directory site-preview
```

Open `http://127.0.0.1:8080/` or `/ru/`. The generator uses the Python standard library; regenerating payment QR PNGs from scratch requires `qrcode[pil]` (`python -m pip install "qrcode[pil]"`). Passing `--reuse-approved-qr` reuses the existing verified QR assets only if their hashes and `tools/support_destinations.json` match `tools/support_qr_snapshot.json`.

## Publishing a release
1. Verify repository URL (`https://github.com/NatOdUa/VisioNAT`), website URL (`https://visionat.nat.od.ua/`), support links, and release artifacts (`VisioNAT-2.3.0-windows-portable.zip` and `VisioNAT-2.3.0-windows-setup.exe`).
2. Keep `ProjectInfo.CandidateWebsite`, `ProjectInfo.CandidateRepository`, `ProjectInfo.CandidateUpdateManifest`, `tools/build_site.py`, and `website/site_config.json` in sync. Only build public releases with `--public-approved`.
3. Update `website/site_config.json` (or a release copy) with `links_verified: true`, `support_enabled: true`, and `release: {"version":"2.3.0","assets":[{"kind":"setup","sha256":"ACTUAL_HEX","size":ACTUAL_BYTES},{"kind":"portable","sha256":"ACTUAL_HEX","size":ACTUAL_BYTES}]}`.
4. Generate the repo HTML (no video binaries in Git):
   ```bash
   python tools/build_site.py --approve-public --reuse-approved-qr
   ```
5. Generate the deployable static site bundle (with hero loop, on-demand sound demos, and QR modal):
   ```bash
   python tools/build_site.py --approve-public --reuse-approved-qr --media-dir C:\tarkgamma\v2\promo_video\v2 --output site-dist
   ```
   Pass `--assets-dir PATH_TO_ASSETS` only if you want to mirror binaries locally; by default download buttons link directly to `https://github.com/NatOdUa/VisioNAT/releases/download/v2.3.0/...` alongside WinGet (`NatOdUa.VisioNAT`) and Scoop (`packaging/scoop/visionat.json`).
6. Deploy only `site-dist/` to the Nginx webroot of `https://visionat.nat.od.ua/` using `packaging/web/nginx-static.example.conf`, remove staging `auth_basic` once verified, and update `updates/stable.txt` atomically **last**.
7. Before a release is published (`release: null`), the generator emits `noindex,nofollow`, `Disallow: /`, and `stable=none`.

## Support page & modal
`tools/support_destinations.json` is the single canonical source of public support destinations (14 channels: Binance Pay + 13 crypto networks); never put private keys, seed phrases, or banking credentials there. Run `python tools/sync_support_cs.py` after any approved change so `src/SupportDestinations.cs` stays in sync.
