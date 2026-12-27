"""Verify generated site layout in headless Chrome without modifying CSS or runtime assets."""
import argparse
import json
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from threading import Thread

from playwright.sync_api import sync_playwright


class Quiet(SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('site', type=Path)
    ap.add_argument('--out-dir', type=Path, required=True)
    ap.add_argument('--chrome', default=r'C:\Program Files\Google\Chrome\Application\chrome.exe')
    args = ap.parse_args()
    dest = args.out_dir.resolve()
    dest.mkdir(parents=True, exist_ok=True)
    server = ThreadingHTTPServer(('127.0.0.1', 0), partial(Quiet, directory=str(args.site)))
    Thread(target=server.serve_forever, daemon=True).start()
    origin = f'http://127.0.0.1:{server.server_port}'
    res = []
    sweep = []
    try:
        with sync_playwright() as pw:
            browser = pw.chromium.launch(
                executable_path=args.chrome,
                headless=True,
                args=['--disable-extensions', '--disable-background-networking']
            )
            version = browser.version
            for width in (280, 320, 360, 390, 768, 1024, 1280):
                ctx = browser.new_context(viewport={'width': width, 'height': 780}, device_scale_factor=1)
                pg = ctx.new_page()
                for f in sorted(args.site.rglob('*.html')):
                    path = f.relative_to(args.site).as_posix()
                    pg.goto(origin + '/' + path, wait_until='load')
                    pg.evaluate("async () => { const imgs = [...document.images]; imgs.forEach(i => { i.loading = 'eager'; }); await Promise.all(imgs.map(i => (i.complete && i.naturalWidth > 0) ? Promise.resolve() : new Promise(r => { i.addEventListener('load', r, {once:true}); i.addEventListener('error', r, {once:true}); }))); await Promise.all(imgs.map(i => i.decode().catch(()=>{}))); await document.fonts.ready; }")
                    result = pg.evaluate("""() => {
                      const q=t=>[...document.querySelectorAll(t)];
                      const controls=q('a[href],button,select,input').filter(e=>e.getBoundingClientRect().width>0);
                      const out=[], misses=[], overlaps=[], clipped=[];
                      const label=e=>(e.textContent.trim()||e.getAttribute('aria-label')||e.tagName).slice(0,65);
                      for(const el of controls){
                        const b=el.getBoundingClientRect();
                        if(b.left< -1 || b.right>innerWidth+1) out.push(label(el));
                      }
                      const walker=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);
                      while(walker.nextNode()){
                        const n=walker.currentNode;
                        if(!n.nodeValue.trim()||!n.parentElement.getClientRects().length || ['STYLE','SCRIPT'].includes(n.parentElement.tagName))continue;
                        const r=document.createRange();r.selectNodeContents(n);
                        for(const rect of r.getClientRects()){
                          if(rect.width===0||rect.height===0)continue;
                          if(rect.left<-1||rect.right>innerWidth+1) clipped.push(n.nodeValue.trim().slice(0,40));
                        }
                      }
                      for(const im of q('img')){
                        if(!im.complete||im.naturalWidth===0) misses.push(im.getAttribute('src'));
                      }
                      for(const card of q('.payment')){
                        const cb=card.getBoundingClientRect();
                        for(const child of card.querySelectorAll('a.button,code.payment-address')){
                          const b=child.getBoundingClientRect();
                          if(b.right>cb.right+0.5 || b.left<cb.left-0.5) overlaps.push([card.querySelector('h3')?.textContent,child.className,Math.round((b.right-cb.right)*10)/10]);
                        }
                      }
                      return {scroll:document.documentElement.scrollWidth, out, misses, overlaps, clipped};
                    }""")
                    res.append({'width': width, 'path': path, **result})
                ctx.close()

            # Check actual site CSS (no patching) across all 111 CSS widths 280..390 px on /ru/support/
            ctx = browser.new_context(viewport={'width': 320, 'height': 780}, device_scale_factor=1)
            pg = ctx.new_page()
            pg.goto(origin + '/ru/support/', wait_until='load')
            pg.evaluate("async () => { const imgs = [...document.images]; imgs.forEach(i => { i.loading = 'eager'; }); await Promise.all(imgs.map(i => (i.complete && i.naturalWidth > 0) ? Promise.resolve() : new Promise(r => { i.addEventListener('load', r, {once:true}); i.addEventListener('error', r, {once:true}); }))); await Promise.all(imgs.map(i => i.decode().catch(()=>{}))); await document.fonts.ready; }")
            for width in range(280, 391):
                pg.set_viewport_size({'width': width, 'height': 780})
                row = pg.evaluate("""() => ({
                    overflow: Math.max(0, document.documentElement.scrollWidth - innerWidth),
                    pastCard: Math.max(0, ...[...document.querySelectorAll('.payment a.button, .payment code.payment-address')].map(a => a.getBoundingClientRect().right - a.closest('.payment').getBoundingClientRect().right))
                })""")
                sweep.append({'width': width, **row})
                if width == 320:
                    pg.screenshot(path=str(dest / 'support_ru_320.png'))
            ctx.close()
            browser.close()
    finally:
        server.shutdown()
        server.server_close()

    (dest / 'layout.json').write_text(
        json.dumps({'browser': version, 'rows': res, 'support_width_sweep': sweep}, ensure_ascii=False, indent=2),
        encoding='utf-8'
    )
    total_bad = 0
    for width in (280, 320, 360, 390, 768, 1024, 1280):
        rows = [r for r in res if r['width'] == width]
        ov = sum(r['scroll'] > width for r in rows)
        out_c = sum(bool(r['out']) for r in rows)
        clip = sum(bool(r['clipped']) for r in rows)
        miss = sum(bool(r['misses']) for r in rows)
        over = sum(bool(r['overlaps']) for r in rows)
        total_bad += (ov + out_c + clip + miss + over)
        print(f"width={width}: pages={len(rows)} overflow={ov} outside_controls={out_c} clipped={clip} img_miss={miss} card_overflow={over}")
    max_sweep_ov = max(r['overflow'] for r in sweep)
    max_sweep_card = max(r['pastCard'] for r in sweep)
    print(f"sweep 280..390 /ru/support/: count={len(sweep)} max_overflow={max_sweep_ov} max_pastCard={max_sweep_card:.2f}")
    if total_bad > 0 or max_sweep_ov > 0 or max_sweep_card > 0.5:
        raise SystemExit(1)


if __name__ == '__main__':
    main()
