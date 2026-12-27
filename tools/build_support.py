"""Offline generator for localized public support pages; payments are never initiated by code."""
import html, json, re
from pathlib import Path
from urllib.parse import urlsplit
ROOT=Path(__file__).resolve().parents[1]
# title, intro, payment, cryptocurrency, network caution, copy, unavailable, nonfinancial, back
T={
'en':['Support the project','VisioNAT is free. Voluntary support helps NAT maintain and improve its projects.','Payment services','Cryptocurrency','Use only the specified network and token. Transfers cannot normally be reversed.','Copy the address or scan the QR code.','Payment details are not published yet.','You can also report issues, improve documentation and share the project.','Back to VisioNAT'],
'ru':['Поддержка проекта','VisioNAT бесплатен. Добровольная поддержка помогает NAT развивать и поддерживать проекты.','Платёжные сервисы','Криптовалюта','Выбирайте только указанные сеть и токен. Переводы обычно необратимы.','Скопируйте адрес или отсканируйте QR-код.','Реквизиты пока не опубликованы.','Также можно сообщить об ошибке, улучшить документацию или рассказать о проекте.','Вернуться к VisioNAT'],
'uk':['Підтримка проєкту','VisioNAT безкоштовний. Добровільна підтримка допомагає NAT розвивати та підтримувати проєкти.','Платіжні сервіси','Криптовалюта','Вибирайте лише зазначену мережу й токен. Перекази зазвичай незворотні.','Скопіюйте адресу або відскануйте QR-код.','Реквізити ще не оприлюднено.','Також можна повідомити про помилку, поліпшити документацію або розповісти про проєкт.','Назад до VisioNAT'],
'de':['Projekt unterstützen','VisioNAT ist kostenlos. Freiwillige Unterstützung hilft NAT bei Pflege und Weiterentwicklung.','Zahlungsdienste','Kryptowährungen','Nur das angegebene Netzwerk und Token verwenden. Überweisungen sind normalerweise unumkehrbar.','Adresse kopieren oder QR-Code scannen.','Zahlungsdaten sind noch nicht veröffentlicht.','Auch Fehlerberichte, Dokumentation und Empfehlungen helfen.','Zurück zu VisioNAT'],
'fr':['Soutenir le projet','VisioNAT est gratuit. Votre soutien volontaire aide NAT à maintenir et améliorer ses projets.','Services de paiement','Cryptomonnaies','Utilisez uniquement le réseau et le jeton indiqués. Les transferts sont généralement irréversibles.','Copiez l’adresse ou scannez le QR code.','Les coordonnées de paiement ne sont pas encore publiées.','Vous pouvez aussi signaler des problèmes, améliorer la documentation et partager le projet.','Retour à VisioNAT'],
'es':['Apoyar el proyecto','VisioNAT es gratuito. El apoyo voluntario ayuda a NAT a mantener y mejorar sus proyectos.','Servicios de pago','Criptomonedas','Usa solo la red y el token indicados. Las transferencias normalmente son irreversibles.','Copia la dirección o escanea el código QR.','Los datos de pago aún no se han publicado.','También puedes informar de errores, mejorar la documentación y compartir el proyecto.','Volver a VisioNAT'],
'pt':['Apoiar o projeto','O VisioNAT é gratuito. O apoio voluntário ajuda a NAT a manter e melhorar os projetos.','Serviços de pagamento','Criptomoedas','Use apenas a rede e o token indicados. As transferências são normalmente irreversíveis.','Copie o endereço ou leia o código QR.','Os dados de pagamento ainda não foram publicados.','Também pode comunicar erros, melhorar a documentação e divulgar o projeto.','Voltar ao VisioNAT'],
'pl':['Wesprzyj projekt','VisioNAT jest bezpłatny. Dobrowolne wsparcie pomaga NAT utrzymywać i rozwijać projekty.','Usługi płatnicze','Kryptowaluty','Używaj wyłącznie wskazanej sieci i tokena. Przelewy są zwykle nieodwracalne.','Skopiuj adres lub zeskanuj kod QR.','Dane płatności nie zostały jeszcze opublikowane.','Możesz też zgłosić błąd, poprawić dokumentację lub polecić projekt.','Wróć do VisioNAT'],
'it':['Sostieni il progetto','VisioNAT è gratuito. Il sostegno volontario aiuta NAT a mantenere e migliorare i progetti.','Servizi di pagamento','Criptovalute','Usa solo la rete e il token indicati. I trasferimenti sono normalmente irreversibili.','Copia l’indirizzo o scansiona il codice QR.','I dati di pagamento non sono ancora pubblicati.','Puoi anche segnalare problemi, migliorare la documentazione e condividere il progetto.','Torna a VisioNAT'],
'zh':['支持项目','VisioNAT 免费使用。自愿支持有助于 NAT 维护和改进项目。','支付服务','加密货币','仅使用指定网络和代币。转账通常不可撤销。','复制地址或扫描二维码。','收款信息尚未发布。','也可以报告问题、改进文档或分享项目。','返回 VisioNAT'],
'ja':['プロジェクトを支援','VisioNAT は無料です。任意の支援は NAT のプロジェクトの維持と改善に役立ちます。','決済サービス','暗号資産','指定されたネットワークとトークンのみ使用してください。送金は通常取り消せません。','アドレスをコピーするか QR コードを読み取ってください。','支払い情報はまだ公開されていません。','問題報告、文書改善、プロジェクトの紹介でも支援できます。','VisioNAT に戻る'],
'ko':['프로젝트 지원','VisioNAT는 무료입니다. 자발적인 지원은 NAT 프로젝트 유지 및 개선에 도움이 됩니다.','결제 서비스','암호화폐','지정된 네트워크와 토큰만 사용하세요. 전송은 일반적으로 취소할 수 없습니다.','주소를 복사하거나 QR 코드를 스캔하세요.','결제 정보는 아직 공개되지 않았습니다.','문제 신고, 문서 개선, 프로젝트 공유도 도움이 됩니다.','VisioNAT로 돌아가기']}
def esc(x): return html.escape(str(x),quote=True)
def generate(out,web,git,verified,enabled,langs,names,indexable=False,reuse_approved_qr=False,version='2.4.2'):
    if enabled and not verified: raise ValueError('Support destinations require verified site links')
    data=json.loads((ROOT/'tools/support_destinations.json').read_text(encoding='utf-8'))
    qrdir=out/'assets/support-qr'
    if enabled:
        qrdir.mkdir(parents=True,exist_ok=True)
        if reuse_approved_qr:
            import hashlib, shutil
            snapshot=json.loads((ROOT/'tools/support_qr_snapshot.json').read_text(encoding='utf-8'))
            digest=lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
            destination_bytes = (ROOT/'tools/support_destinations.json').read_bytes()
            canonical_bytes = destination_bytes.replace(b'\r\n', b'\n')
            if hashlib.sha256(canonical_bytes).hexdigest() != snapshot['destinations_sha256']:
                raise ValueError('Support addresses changed; regenerate and verify QR codes')
            expected={r['id']+'.png' for r in data['networks']}|{'binance_pay.png'}
            if set(snapshot['qr_sha256']) != expected: raise ValueError('QR snapshot missing or extra files')
            for name,sha in snapshot['qr_sha256'].items():
                src=ROOT/'website/assets/support-qr'/name
                if digest(src)!=sha: raise ValueError('Approved QR snapshot mismatch: '+name)
                dst=qrdir/name
                if src.resolve()!=dst.resolve(): shutil.copy2(src,dst)
        else:
            import qrcode
        def qr(id,value):
            if reuse_approved_qr: return
            q=qrcode.QRCode(error_correction=qrcode.constants.ERROR_CORRECT_M,box_size=6,border=4);q.add_data(value);q.make(fit=True);q.make_image(fill_color='black',back_color='white').save(qrdir/(id+'.png'))
        for row in data['networks']:
            assert re.fullmatch('[a-z0-9]+',row['id']);qr(row['id'],row['address'])
        for key,host in [('binance_pay','app.binance.com')]:
            p=urlsplit(data[key]);assert p.scheme=='https' and p.netloc==host and not p.query and not p.fragment;qr(key,data[key])
        assert len({row['id'] for row in data['networks']})==len(data['networks'])
    else:
        # refuse stale generated payment QR files in reusable output
        if qrdir.exists():
            for p in qrdir.glob('*.png'): p.unlink()
    for lang,name in zip(langs,names):
        t=T[lang];base='' if lang=='en' else lang+'/';prefix='../' if lang=='en' else '../../';dir=out/base/'support';dir.mkdir(parents=True,exist_ok=True)
        nav=''.join(f'<a href="{prefix}{"" if l=="en" else l+"/"}support/index.html" lang="{l}"'+(' aria-current="page"' if l==lang else '')+'>'+esc(n)+'</a>' for l,n in zip(langs,names))
        canonical=web+base+'support/';alts=''.join(f'<link rel="alternate" hreflang="{l}" href="{esc(web+("" if l=="en" else l+"/")+"support/")}">' for l in langs)
        def image(id):return f'<img class="payment-qr" src="{prefix}assets/support-qr/{id}.png" width="140" height="140" alt="QR — {esc(id)}" loading="lazy">'
        def text(v):return '<code class="payment-address" dir="ltr">'+esc(v)+'</code>'
        def service(id,label):return '<article class="card payment"><h3>'+label+'</h3><div class="payment-body">'+image(id)+'<div><a class="button" href="'+esc(data[id])+'" rel="noreferrer">'+label+'</a>'+text(data[id])+'</div></div></article>'
        content='<p class="notice">'+esc(t[6])+'</p>'
        if enabled:
            content='<h2>'+esc(t[2])+'</h2><div class="payment-grid">'+service('binance_pay','Binance Pay')+'</div><section class="section"><h2>'+esc(t[3])+'</h2><p class="notice">'+esc(t[4])+'</p><p>'+esc(t[5])+'</p><div class="payment-grid">'+''.join('<article class="card payment"><h3>'+esc(row['network'])+'</h3><p>'+esc(row['assets'])+'</p><div class="payment-body">'+image(row['id'])+text(row['address'])+'</div></article>' for row in data['networks'])+'</div></section>'
        feedback='<p>'+esc(t[7])+'</p>'+(f'<a href="{esc(git)}">Git</a> · <a href="{esc(git+"/issues")}">Issues</a>' if verified else '')
        page=f'''<!doctype html><html lang="{lang}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="referrer" content="no-referrer">{'' if indexable else '<meta name="robots" content="noindex,nofollow">'}<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'self'; img-src 'self'; base-uri 'none'; form-action 'none'"><title>VisioNAT — {esc(t[0])}</title><link rel="stylesheet" href="{prefix}assets/style.css"><link rel="icon" href="{prefix}assets/favicon.ico"><link rel="canonical" href="{esc(canonical)}">{alts}<link rel="alternate" hreflang="x-default" href="{esc(web+'support/')}"></head><body><header class="site-header"><div class="container header-inner"><a class="brand" href="../index.html"><img src="{prefix}assets/logo.svg" width="32" height="32" alt=""><span>VisioNAT</span></a><a class="btn btn-secondary btn-sm" href="../index.html">{esc(t[8])}</a></div></header><main class="container"><div class="languages-bar">{nav}</div><section class="section"><h1>{esc(t[0])}</h1><p class="hero-sub">{esc(t[1])}</p>{content}</section><section class="section">{feedback}</section></main><footer class="site-footer"><div class="container footer-inner"><div class="footer-left"><strong>VisioNAT v{esc(version)} • NAT (nertyog)</strong><span>MIT License · <a href="https://nat.od.ua/" target="_blank" rel="noopener noreferrer">nat.od.ua</a> · <a href="mailto:info@nat.od.ua">info@nat.od.ua</a></span></div></div></footer></body></html>'''
        (dir/'index.html').write_text(page,encoding='utf-8')
